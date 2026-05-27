using System;
using UnityEngine.Rendering;

namespace URP {
    [Serializable, VolumeComponentMenu("Custom/Ditherer")]
    public class DithererVolume : VolumeComponent, IPostProcessComponent {
        public ClampedFloatParameter spread         = new ClampedFloatParameter(0.5f, 0f, 1f);
        public ClampedIntParameter  redColorCount   = new ClampedIntParameter(2, 2, 16);
        public ClampedIntParameter  greenColorCount = new ClampedIntParameter(2, 2, 16);
        public ClampedIntParameter  blueColorCount  = new ClampedIntParameter(2, 2, 16);
        public ClampedIntParameter  bayerLevel      = new ClampedIntParameter(0, 0, 2);
        public ClampedIntParameter  downSamples     = new ClampedIntParameter(0, 0, 8);
        public BoolParameter        pointFilterDown = new BoolParameter(false);

        public bool IsActive() => true;
        public bool IsTileCompatible() => false;
    }
}
