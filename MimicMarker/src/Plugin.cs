// MimicMarker: makes a Mimic that is posing as a chest look like one: red chest and a red outline through walls.
// Every player's game knows which chests are Mimics, so it works in anyone's lobby. Client-side only.
// Written in C# 5 (built with the .NET Framework csc.exe).
using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChromaShared;
using HarmonyLib;
using RoR2;
using UnityEngine;

namespace MimicMarker
{
    [BepInDependency(SettingsPage.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Guid, "MimicMarker", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chroma.mimicmarker";
        public const string Version = "1.0.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> RedChest, Outline, PromptWarning;
        internal static ConfigEntry<float> Range;

        void Awake()
        {
            Log = Logger;
            RedChest = Config.Bind("Marks", "Red Chest", true, "Colour the Mimic's chest red. Off leaves it looking like a normal chest.");
            Outline = Config.Bind("Marks", "Red Outline", true, "Draw a red outline around the chest, which shows through walls.");
            PromptWarning = Config.Bind("Marks", "Prompt Warning", true, "Put MIMIC! in front of the chest's open prompt when you stand at it.");
            Range = Config.Bind("Marks", "Range", 150f,
                new ConfigDescription("How far away, in metres, the outline shows. Further warns sooner; nearer keeps the screen clearer.",
                    new AcceptableValueRange<float>(10f, 1000f)));
            SettingsPage.Add(this, Config, Log, "Marks Mimics that are posing as chests.");
            var harmony = new Harmony(Guid);
            try
            {
                harmony.Patch(AccessTools.Method(typeof(MimicController), "Awake"),
                    postfix: new HarmonyMethod(typeof(Plugin), "AfterMimicAwake"));
            }
            catch (Exception e)
            {
                Log.LogError("MimicMarker failed to start and is off, so Mimics are not marked: " + e);
                return;
            }
            // On its own, so a game change to the prompt only loses the warning and the chest is still marked.
            try
            {
                harmony.Patch(AccessTools.Method(typeof(PurchaseInteraction), "GetContextString"),
                    postfix: new HarmonyMethod(typeof(Plugin), "AfterContextString"));
            }
            catch (Exception e)
            {
                Log.LogWarning("The open prompt will not warn about Mimics: " + e);
            }
            Log.LogInfo("MimicMarker loaded.");
        }

        static void AfterMimicAwake(MimicController __instance)
        {
            __instance.gameObject.AddComponent<Marker>();
        }

        static void AfterContextString(PurchaseInteraction __instance, ref string __result)
        {
            if (!PromptWarning.Value) return;
            var marker = __instance.GetComponent<Marker>();
            if (marker && marker.Disguised) __result = "<color=#FF4040><b>MIMIC!</b></color> " + __result;
        }
    }

    // Sits on every Mimic for its whole life, since one can reveal itself, burrow, and pose as a chest again elsewhere.
    class Marker : MonoBehaviour
    {
        // Tune the colours here.
        static readonly Color ChestColour = new Color(1f, 0.08f, 0.08f, 1f);      // multiplies the chest's own colours
        static readonly Color OutlineColour = new Color(1f, 0.05f, 0.05f, 1f);

        const float RendererRefreshSeconds = 0.5f;
        const float RetrySeconds = 5f;      // how long a Mimic goes unmarked after an error

        static readonly int ColourId = Shader.PropertyToID("_Color");

        public bool Disguised { get; private set; }

        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Renderer> tinted = new List<Renderer>();
        EntityStateMachine bodyMachine, disguiseMachine;
        ModelLocator modelLocator;
        MaterialPropertyBlock block;
        float nextRendererRefresh, retryAt;
        bool outlineOn, errorLogged;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            modelLocator = GetComponent<ModelLocator>();
            bodyMachine = EntityStateMachine.FindByCustomName(gameObject, "Body");
            disguiseMachine = EntityStateMachine.FindByCustomName(gameObject, "Disguise");
        }

        // After the game's own model update, which rewrites each renderer's properties but leaves ones it doesn't use.
        void LateUpdate()
        {
            if (Time.time < retryAt) return;
            try { Step(); }
            catch (Exception e)
            {
                retryAt = Time.time + RetrySeconds;
                // Once per Mimic, because an error that doesn't pass would fill the log.
                if (!errorLogged) Plugin.Log.LogError("MimicMarker could not mark a Mimic, and keeps trying every " + RetrySeconds + " seconds: " + e);
                errorLogged = true;
                try { Clear(); } catch (Exception) { }
            }
        }

        void Step()
        {
            bool now = IsChest();
            if (now != Disguised)
            {
                Disguised = now;
                nextRendererRefresh = 0f;
                if (now) Plugin.Log.LogInfo("Mimic marked at " + transform.position + ".");
                else Clear();
            }
            if (!Disguised) return;

            if (Time.time >= nextRendererRefresh)
            {
                nextRendererRefresh = Time.time + RendererRefreshSeconds;
                FindRenderers();
            }
            if (Plugin.RedChest.Value) Tint(); else Untint();

            var cam = CameraRigController.readOnlyInstancesList.Count > 0 ? CameraRigController.readOnlyInstancesList[0].sceneCam : null;
            bool inRange = cam && Vector3.Distance(cam.transform.position, transform.position) <= Plugin.Range.Value;
            SetOutline(inRange && Plugin.Outline.Value && renderers.Count > 0);
        }

        // The states are sent to every player, so this is right for a guest too. Spawn is the chest rising out of the
        // ground, just before it settles into Idle.
        bool IsChest()
        {
            var body = bodyMachine ? bodyMachine.state : null;
            if (body is EntityStates.Mimic.Chest.Idle || body is EntityStates.Mimic.Chest.Spawn) return true;
            if (body is EntityStates.Mimic.Chest.MimicRevealBaseState) return false;
            return disguiseMachine && disguiseMachine.state is EntityStates.Mimic.Monster.IsDisguisedState;
        }

        void FindRenderers()
        {
            renderers.Clear();
            var model = modelLocator ? modelLocator.modelTransform : null;
            if (!model) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>(false))
                if (r.enabled && (r is MeshRenderer || r is SkinnedMeshRenderer)) renderers.Add(r);
        }

        void Tint()
        {
            foreach (var r in renderers)
            {
                if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(ColourId)) continue;
                r.GetPropertyBlock(block);
                block.SetColor(ColourId, ChestColour);
                r.SetPropertyBlock(block);
                if (!tinted.Contains(r)) tinted.Add(r);
            }
        }

        // A property block can't drop one entry, so the material's own colour is written back instead.
        void Untint()
        {
            foreach (var r in tinted)
            {
                if (!r || !r.sharedMaterial || !r.sharedMaterial.HasProperty(ColourId)) continue;
                r.GetPropertyBlock(block);
                block.SetColor(ColourId, r.sharedMaterial.GetColor(ColourId));
                r.SetPropertyBlock(block);
            }
            tinted.Clear();
        }

        // The game calls this after adding its own outlines, so red wins over the yellow one a chest gets up close.
        // Subscribed only while needed: the game skips the outline pass when nobody is listening.
        void SetOutline(bool on)
        {
            if (on == outlineOn) return;
            outlineOn = on;
            if (on) OutlineHighlight.onPreRenderOutlineHighlight += DrawOutline;
            else OutlineHighlight.onPreRenderOutlineHighlight -= DrawOutline;
        }

        void DrawOutline(OutlineHighlight outline)
        {
            foreach (var r in renderers)
                if (r) outline.AddHighlight(r, OutlineColour);
        }

        void Clear()
        {
            SetOutline(false);
            Untint();
        }

        void OnDisable()
        {
            Disguised = false;
            SetOutline(false);
        }

        void OnDestroy()
        {
            SetOutline(false);
        }
    }
}
