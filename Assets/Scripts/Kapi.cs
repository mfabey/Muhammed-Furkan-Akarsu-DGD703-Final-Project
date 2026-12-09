using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    public class Kapi
    {
        public int i; public float x;
        public List<Yolcu> kuyruk = new List<Yolcu>();
        public List<Yolcu> icerdekiler = new List<Yolcu>();
        public int dolu, kapasite, azami, sonrakiSlot, inecek;
        public float acik, binisT, inisT, sikismaT, esyaT, salinim;
        public bool kapandi, tamDolu, esya, esyaBakildi;
        public Yolcu sikisan, binen;
        public int Tasan => Mathf.Max(0, dolu - kapasite);
    }
}
