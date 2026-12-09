using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    public class OyuncuDurumu
    {
        public int no;
        public float x, z = 1.5f, yaw = Mathf.PI, pitch;
        public Vector2 hizVektor;
        public float dayaniklilik, dinlenmeT, itT, itK, tekmeBekleme, dudukBekleme;
        public int kombo; public float komboT;
        public int sonItisKare;
    }
}
