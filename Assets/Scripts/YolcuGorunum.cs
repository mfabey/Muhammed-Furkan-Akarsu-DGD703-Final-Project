using System.Collections.Generic;
using UnityEngine;

namespace MetroKapisi
{
    public class YolcuGorunum
    {
        public Yolcu p; public Beden b; public GameObject kok; public Transform donus, govde;
        public float olcek = 1f, ez, ezHiz, camK, yawGor, faz, egiklik, hizGor, hareketSure; public bool kos, yeni = true; public int damga;
        public readonly List<GameObject> ekler = new List<GameObject>();
        public Transform valiz;
        public Vector3 KafaDunya => b.kafa != null ? b.kafa.position + Vector3.up * 0.12f * olcek : kok.transform.position + Vector3.up * 1.6f;
    }
}
