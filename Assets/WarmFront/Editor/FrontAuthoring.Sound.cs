using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WarmFront.Infrastructure;

namespace WarmFront.Editor
{
    public partial class FrontAuthoring
    {
        private static AudioClip ReadClip(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Art/Audio/" + filename);
        }

        private static AudioSource SetAudio(Transform parent, string name, AudioClip clip, bool isLooping)
        {
            AudioSource audio = CreateGroup(name, parent, Vector3.zero).gameObject.AddComponent<AudioSource>();
            audio.clip = clip;
            audio.loop = isLooping;
            audio.playOnAwake = isLooping && clip != null;
            audio.volume = 0.1f;
            audio.priority = 160;
            return audio;
        }

        private FlightEffects BuildEffects(Transform parent, MeshRenderer[][] courseMarkers)
        {
            AudioSource air = SetAudio(parent, "Airflow recording", ReadClip("Airflow.wav"), true);
            AudioSource music = SetAudio(parent, "Soundtrack", ReadClip("Liquid Flame.mp3"), true);
            AudioSource events = SetAudio(parent, "Gate calls", null, false);
            events.volume = 1f;
            List<MeshRenderer> markers = new();
            int[] counts = new int[courseMarkers.Length];
            for (int course = 0; course < courseMarkers.Length; course++)
            {
                counts[course] = courseMarkers[course].Length;
                markers.AddRange(courseMarkers[course]);
            }

            FlightEffects effects = parent.gameObject.AddComponent<FlightEffects>();
            TrailRenderer[] trails = parent.root.GetComponentsInChildren<TrailRenderer>();
            Material activeGuide = CreateMark("Active Ivory Gate", "fff0bd");
            Material activeFinish = CreateMark("Active Coral Gate", "fb987b");
            activeGuide.SetFloat("_Pulse", 1f);
            activeFinish.SetFloat("_Pulse", 1f);
            effects.SetUp(air, music, events, ReadClip("Gate.wav"), ReadClip("Finish.wav"), ReadClip("Failure.wav"),
                markers.ToArray(), counts, trails, activeGuide, activeFinish);
            return effects;
        }
    }
}
