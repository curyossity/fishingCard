"""Generates images with the local ComfyUI server (free, runs on this machine's GPU; nothing is sent anywhere else).

Model: Z-Image Turbo (Tongyi-MAI, Apache-2.0; ComfyUI packaging Comfy-Org/Z-Image-Turbo: int8 diffusion model, Qwen3-4B fp8 text
encoder, ae VAE) + tarn59 pixel-art-style LoRA (Apache-2.0), installed under .local-tools/comfyui (git-ignored). Start the
server first:
    .local-tools/comfyui/ComfyUI_windows_portable/run_nvidia_gpu.bat   (or the background launcher used by the art tasks)

Each output PNG gets a sidecar JSON with the exact prompt, negative prompt, seed, size, steps, sampler, model and LoRA, so
every generated asset keeps its provenance.

Usage:
    python Tools/Art/comfy_generate.py --prompt "..." --out Docs/UIThemes/FishingShop/Generated/room --seeds 1 2 3
Options: --negative, --width 1344 --height 768, --steps 9, --cfg 1.0, --lora 1.0, --server http://127.0.0.1:8188,
         --init layout.png --denoise .72 (image-to-image from a composition blockout)
"""
import argparse
import json
import sys
import time
import urllib.parse
import urllib.request
import uuid
from pathlib import Path

DIFFUSION = "z_image_turbo_int8_convrot.safetensors"
TEXT_ENCODER = "qwen_3_4b_fp8_mixed.safetensors"
VAE = "ae.safetensors"
CHECKPOINT = DIFFUSION
LORA = "pixel_art_style_z_image_turbo.safetensors"
DEFAULT_NEGATIVE = ("3d render, photo, photorealistic, blurry, smooth gradients, vector art, anti-aliasing, jpeg artifacts, text, "
                    "watermark, signature, logo, frame, border, cropped, deformed, extra limbs, extra fingers")


def workflow(prompt, negative, seed, width, height, steps, cfg, lora, init=None, denoise=1.0):
    """ComfyUI API-format graph: Z-Image Turbo (diffusion model, Qwen3 text encoder, VAE) -> pixel-art LoRA -> text encodes ->
    KSampler -> VAE decode -> save. Turbo is distilled: few steps and cfg 1 (the negative prompt has little effect). With an
    init image (already uploaded to ComfyUI's input folder) the latent starts from it, so a rough layout blockout keeps the
    composition while the model adds detail; denoise sets how much is repainted."""
    graph = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": DIFFUSION, "weight_dtype": "default"}},
        "11": {"class_type": "CLIPLoader", "inputs": {"clip_name": TEXT_ENCODER, "type": "lumina2"}},
        "12": {"class_type": "VAELoader", "inputs": {"vae_name": VAE}},
        "2": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["11", 0], "lora_name": LORA,
                                                       "strength_model": lora, "strength_clip": lora}},
        "3": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": prompt}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["2", 1], "text": negative}},
        "5": {"class_type": "EmptySD3LatentImage", "inputs": {"width": width, "height": height, "batch_size": 1}},
        "6": {"class_type": "KSampler", "inputs": {"model": ["2", 0], "positive": ["3", 0], "negative": ["4", 0], "latent_image": ["5", 0],
                                                     "seed": seed, "steps": steps, "cfg": cfg, "sampler_name": "res_multistep",
                                                     "scheduler": "simple", "denoise": 1.0}},
        "7": {"class_type": "VAEDecode", "inputs": {"samples": ["6", 0], "vae": ["12", 0]}},
        "8": {"class_type": "SaveImage", "inputs": {"images": ["7", 0], "filename_prefix": "deepwater"}},
    }
    if init:
        graph["9"] = {"class_type": "LoadImage", "inputs": {"image": init}}
        graph["10"] = {"class_type": "VAEEncode", "inputs": {"pixels": ["9", 0], "vae": ["12", 0]}}
        graph["6"]["inputs"]["latent_image"] = ["10", 0]
        graph["6"]["inputs"]["denoise"] = denoise
        del graph["5"]
    return graph


def upload(server, path):
    """Uploads a local image to ComfyUI's input folder and returns the name to load it by."""
    boundary = "----deepwater" + uuid.uuid4().hex
    data = Path(path).read_bytes(); name = Path(path).name
    crlf = "\r\n"
    head = (f"--{boundary}{crlf}Content-Disposition: form-data; name=\"image\"; filename=\"{name}\"{crlf}"
            f"Content-Type: image/png{crlf}{crlf}").encode()
    tail = (f"{crlf}--{boundary}{crlf}Content-Disposition: form-data; name=\"overwrite\"{crlf}{crlf}true{crlf}--{boundary}--{crlf}").encode()
    body = head + data + tail
    req = urllib.request.Request(server + "/upload/image", data=body, headers={"Content-Type": "multipart/form-data; boundary=" + boundary})
    with urllib.request.urlopen(req, timeout=120) as r:
        return json.loads(r.read())["name"]


def call(server, path, data=None):
    req = urllib.request.Request(server + path, data=json.dumps(data).encode() if data is not None else None,
                                 headers={"Content-Type": "application/json"} if data is not None else {})
    with urllib.request.urlopen(req, timeout=600) as r:
        return r.read()


def generate(args, seed, out):
    client = str(uuid.uuid4())
    init = upload(args.server, args.init) if args.init else None
    graph = workflow(args.prompt, args.negative, seed, args.width, args.height, args.steps, args.cfg, args.lora, init, args.denoise)
    prompt_id = json.loads(call(args.server, "/prompt", {"prompt": graph, "client_id": client}))["prompt_id"]
    deadline = time.time() + 900
    while time.time() < deadline:
        history = json.loads(call(args.server, "/history/" + prompt_id))
        if prompt_id in history:
            entry = history[prompt_id]
            if entry.get("status", {}).get("status_str") == "error":
                raise RuntimeError(json.dumps(entry["status"], indent=1)[:2000])
            images = [img for node in entry["outputs"].values() for img in node.get("images", [])]
            if images:
                img = images[0]
                query = urllib.parse.urlencode({"filename": img["filename"], "subfolder": img["subfolder"], "type": img["type"]})
                png = call(args.server, "/view?" + query)
                path = Path(f"{out}-s{seed}.png"); path.parent.mkdir(parents=True, exist_ok=True); path.write_bytes(png)
                path.with_suffix(".json").write_text(json.dumps({
                    "tool": "ComfyUI (local)", "model": "Z-Image Turbo", "diffusion": DIFFUSION, "text_encoder": TEXT_ENCODER, "lora": LORA, "lora_strength": args.lora,
                    "prompt": args.prompt, "negative": args.negative, "seed": seed, "width": args.width, "height": args.height,
                    "steps": args.steps, "cfg": args.cfg, "sampler": "res_multistep simple",
                    "init_image": args.init, "denoise": args.denoise if args.init else 1.0}, indent=2))
                return path
        time.sleep(1)
    raise TimeoutError("ComfyUI did not finish in time")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--prompt", required=True)
    ap.add_argument("--negative", default=DEFAULT_NEGATIVE)
    ap.add_argument("--out", required=True)
    ap.add_argument("--seeds", type=int, nargs="+", default=[1])
    ap.add_argument("--width", type=int, default=1344)
    ap.add_argument("--height", type=int, default=768)
    ap.add_argument("--steps", type=int, default=9)
    ap.add_argument("--cfg", type=float, default=1.0)
    ap.add_argument("--lora", type=float, default=1.0)
    ap.add_argument("--server", default="http://127.0.0.1:8188")
    ap.add_argument("--init", help="layout blockout to start from (image-to-image)")
    ap.add_argument("--denoise", type=float, default=.72)
    args = ap.parse_args()
    for seed in args.seeds:
        print("wrote", generate(args, seed, args.out), flush=True)


if __name__ == "__main__":
    sys.exit(main())
