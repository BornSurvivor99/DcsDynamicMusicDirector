import torch


def pick_device() -> str:
    """The NVIDIA GPU if PyTorch can use one (CUDA), otherwise the CPU."""
    return "cuda" if torch.cuda.is_available() else "cpu"
