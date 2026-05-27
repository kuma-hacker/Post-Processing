using System;
using UnityEngine.Rendering;

namespace URP {
    [Serializable, VolumeComponentMenu("Custom/Pixel Art Filter")]
    public class PixelArtFilterVolume : VolumeComponent, IPostProcessComponent {
        public ClampedIntParameter downSamples = new ClampedIntParameter(0, 0, 8);

        public bool IsActive() => downSamples.value > 0;
        public bool IsTileCompatible() => false;
    }
}
