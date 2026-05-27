using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace URP {
    [Serializable, VolumeComponentMenu("Custom/Palette Swapper")]
    public class PaletteSwapperVolume : VolumeComponent, IPostProcessComponent {
        public TextureParameter colorPalette = new TextureParameter(null);
        public BoolParameter    invert       = new BoolParameter(false);

        public bool IsActive() => colorPalette.value != null;
        public bool IsTileCompatible() => false;
    }
}
