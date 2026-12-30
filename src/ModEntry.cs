using System;
using System.Collections.Generic;
using EPOOutline;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace Yufilp.GpuLite
{
    public sealed class ModEntry : IMod
    {
        private const string DefaultModId = "yufilp.gpu_lite";
        private const string OptionSectionId = "display";
        private const string OptionPostProcessing = "disable_postprocessing";
        private const string OptionOutliner = "disable_outliner";
        private const string OptionHdr = "disable_hdr";

        private ModLog log;
        private string modId = DefaultModId;

        private bool disablePostProcessing;
        private bool disableOutliner;
        private bool disableHdr;

        private readonly List<PostProcessLayer> trackedPostProcessLayers = new List<PostProcessLayer>();
        private readonly List<bool> postProcessLayerWasEnabled = new List<bool>();
        private readonly List<Outliner> trackedOutliners = new List<Outliner>();
        private readonly List<bool> outlinerWasEnabled = new List<bool>();
        private readonly List<Camera> trackedCameras = new List<Camera>();
        private readonly List<bool> cameraWasHdr = new List<bool>();

        public void Init(ModManifest manifest)
        {
            modId = manifest.ID;
            log = new ModLog(manifest);
            disablePostProcessing = LoadBool(OptionPostProcessing);
            disableOutliner = LoadBool(OptionOutliner);
            disableHdr = LoadBool(OptionHdr);
        }

        public void OnEnable()
        {
            ModHelper.AddGameOptionToggle(
                modId,
                OptionSectionId,
                OptionPostProcessing,
                () => "关闭后处理",
                () => disablePostProcessing,
                SetDisablePostProcessing,
                () => "禁用场景中所有 PostProcessLayer 组件，关闭 Bloom、Vignette 等后处理，降低 GPU 负担。");

            ModHelper.AddGameOptionToggle(
                modId,
                OptionSectionId,
                OptionOutliner,
                () => "关闭描边（Outliner）",
                () => disableOutliner,
                SetDisableOutliner,
                () => "禁用场景中所有 EPOOutline.Outliner 组件，停止描边渲染，降低 GPU 负担。");

            ModHelper.AddGameOptionToggle(
                modId,
                OptionSectionId,
                OptionHdr,
                () => "关闭HDR",
                () => disableHdr,
                SetDisableHdr,
                () => "关闭场景中所有相机的 HDR 渲染，降低显存带宽和 GPU 负担。");

            ModHook.OnNewGameStarted += HandleNewGameStarted;
            ModHook.OnGameLoadedNormal += Apply;
            ModHook.OnReturningStoreLate += Apply;
            ModHook.OnShutterOpenedEarly += Apply;

            if (disablePostProcessing || disableOutliner || disableHdr)
            {
                Apply();
                try
                {
                    ModHelper.Delay(modId, 0.5f, Apply);
                }
                catch (Exception ex)
                {
                    LogWarning("安排延迟应用失败：" + ex.Message);
                }
                Log("模组已启用，当前状态：" + DescribeStates() + "。");
            }
            else
            {
                Log("模组已启用；三个开关默认均为关闭，可在 选项 > 显示 中打开。");
            }
        }

        public void OnDisable()
        {
            ModHook.OnNewGameStarted -= HandleNewGameStarted;
            ModHook.OnGameLoadedNormal -= Apply;
            ModHook.OnReturningStoreLate -= Apply;
            ModHook.OnShutterOpenedEarly -= Apply;
            ModHelper.RemoveGameOptions(modId);
            ModHelper.StopAllCoroutines(modId);
            RestoreEverything();
        }

        private void HandleNewGameStarted(string scenarioId)
        {
            Apply();
        }

        private string PreferenceKey(string optionId)
        {
            return modId + "." + optionId;
        }

        private bool LoadBool(string optionId)
        {
            try
            {
                return PlayerPrefs.GetInt(PreferenceKey(optionId), 0) != 0;
            }
            catch (Exception ex)
            {
                LogWarning("读取开关状态失败：" + ex.Message);
                return false;
            }
        }

        private void SaveBool(string optionId, bool value)
        {
            try
            {
                PlayerPrefs.SetInt(PreferenceKey(optionId), value ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                LogWarning("保存开关状态失败：" + ex.Message);
            }
        }

        private void SetDisablePostProcessing(bool value)
        {
            if (value == disablePostProcessing)
            {
                return;
            }

            disablePostProcessing = value;
            SaveBool(OptionPostProcessing, value);
            try
            {
                ApplyPostProcessing(value);
            }
            catch (Exception ex)
            {
                LogError("切换后处理时出错：" + ex);
            }
        }

        private void SetDisableOutliner(bool value)
        {
            if (value == disableOutliner)
            {
                return;
            }

            disableOutliner = value;
            SaveBool(OptionOutliner, value);
            try
            {
                ApplyOutliner(value);
            }
            catch (Exception ex)
            {
                LogError("切换描边时出错：" + ex);
            }
        }

        private void SetDisableHdr(bool value)
        {
            if (value == disableHdr)
            {
                return;
            }

            disableHdr = value;
            SaveBool(OptionHdr, value);
            try
            {
                ApplyHdr(value);
            }
            catch (Exception ex)
            {
                LogError("切换 HDR 时出错：" + ex);
            }
        }

        private void Apply()
        {
            try
            {
                ApplyPostProcessing(disablePostProcessing);
                ApplyOutliner(disableOutliner);
                ApplyHdr(disableHdr);
            }
            catch (Exception ex)
            {
                LogError("应用设置时出错：" + ex);
            }
        }

        private void RestoreEverything()
        {
            try
            {
                ApplyPostProcessing(false);
                ApplyOutliner(false);
                ApplyHdr(false);
            }
            catch (Exception ex)
            {
                LogError("恢复原版效果时出错：" + ex);
            }
        }

        private void ApplyPostProcessing(bool disable)
        {
            if (disable)
            {
                PostProcessLayer[] layers = UnityEngine.Object.FindObjectsOfType<PostProcessLayer>(true);
                for (int i = 0; i < layers.Length; i++)
                {
                    PostProcessLayer layer = layers[i];
                    if (layer == null)
                    {
                        continue;
                    }

                    int index = trackedPostProcessLayers.IndexOf(layer);
                    if (index < 0)
                    {
                        trackedPostProcessLayers.Add(layer);
                        postProcessLayerWasEnabled.Add(layer.enabled);
                        index = trackedPostProcessLayers.Count - 1;
                    }

                    if (layer.enabled)
                    {
                        layer.enabled = false;
                    }
                }
                return;
            }

            for (int i = 0; i < trackedPostProcessLayers.Count; i++)
            {
                PostProcessLayer layer = trackedPostProcessLayers[i];
                if (layer != null)
                {
                    layer.enabled = postProcessLayerWasEnabled[i];
                }
            }
            trackedPostProcessLayers.Clear();
            postProcessLayerWasEnabled.Clear();
        }

        private void ApplyOutliner(bool disable)
        {
            if (disable)
            {
                Outliner[] outliners = UnityEngine.Object.FindObjectsOfType<Outliner>(true);
                for (int i = 0; i < outliners.Length; i++)
                {
                    Outliner outliner = outliners[i];
                    if (outliner == null)
                    {
                        continue;
                    }

                    int index = trackedOutliners.IndexOf(outliner);
                    if (index < 0)
                    {
                        trackedOutliners.Add(outliner);
                        outlinerWasEnabled.Add(outliner.enabled);
                        index = trackedOutliners.Count - 1;
                    }

                    if (outliner.enabled)
                    {
                        outliner.enabled = false;
                    }
                }
                return;
            }

            for (int i = 0; i < trackedOutliners.Count; i++)
            {
                Outliner outliner = trackedOutliners[i];
                if (outliner != null)
                {
                    outliner.enabled = outlinerWasEnabled[i];
                }
            }
            trackedOutliners.Clear();
            outlinerWasEnabled.Clear();
        }

        private void ApplyHdr(bool disable)
        {
            if (disable)
            {
                Camera[] cameras = UnityEngine.Object.FindObjectsOfType<Camera>(true);
                for (int i = 0; i < cameras.Length; i++)
                {
                    Camera camera = cameras[i];
                    if (camera == null)
                    {
                        continue;
                    }

                    int index = trackedCameras.IndexOf(camera);
                    if (index < 0)
                    {
                        trackedCameras.Add(camera);
                        cameraWasHdr.Add(camera.allowHDR);
                        index = trackedCameras.Count - 1;
                    }

                    if (camera.allowHDR)
                    {
                        camera.allowHDR = false;
                    }
                }
                return;
            }

            for (int i = 0; i < trackedCameras.Count; i++)
            {
                Camera camera = trackedCameras[i];
                if (camera != null)
                {
                    camera.allowHDR = cameraWasHdr[i];
                }
            }
            trackedCameras.Clear();
            cameraWasHdr.Clear();
        }

        private string DescribeStates()
        {
            return "后处理=" + (disablePostProcessing ? "已关闭" : "原样")
                + "，描边=" + (disableOutliner ? "已关闭" : "原样")
                + "，HDR=" + (disableHdr ? "已关闭" : "原样");
        }

        private void Log(string message)
        {
            if (log != null)
            {
                log.Log(message);
            }
        }

        private void LogWarning(string message)
        {
            if (log != null)
            {
                log.Warning(message);
            }
        }

        private void LogError(string message)
        {
            if (log != null)
            {
                log.Error(message);
            }
        }
    }
}
