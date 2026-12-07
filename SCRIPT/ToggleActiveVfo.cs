using System;
using IOComm;

namespace DXLog.net
{
    /// <summary>
    /// Toggles VFO A/B on the physical radio associated with the keyboard that
    /// invoked this script. Add this source file through Tools > Scripts Manager
    /// and assign the backslash key as its shortcut.
    /// </summary>
    public class ToggleActiveVfo : ScriptClass
    {
        public void Initialize(FrmMain main)
        {
        }

        public void Deinitialize()
        {
        }

        public void Main(FrmMain main, ContestData cdata, COMMain comMain)
        {
            if (main == null || cdata == null || comMain == null)
                return;

            int radioNumber = GetTargetRadio(main, cdata);
            if (radioNumber != 1 && radioNumber != 2)
            {
                main.SetMainStatusText("Toggle VFO: unable to determine the target radio.");
                return;
            }

            bool transmitting = radioNumber == 1
                ? cdata.Radio1_TXStatus
                : cdata.Radio2_TXStatus;
            if (transmitting)
            {
                main.SetMainStatusText(String.Format(
                    "Toggle VFO: Radio {0} is transmitting; VFO switch blocked.", radioNumber));
                return;
            }

            // In SO1R, DXLog already exposes the complete native operation,
            // including its private queued CAT command and logging-line update.
            if (cdata.OPTechnique == ContestData.Technique.SO1R)
            {
                main.SwapFocus(false);
                return;
            }

            // SO2V represents one physical radio split across two logical radio
            // lines. Let DXLog perform that specialized native operation too.
            if (cdata.OPTechnique == ContestData.Technique.SO2V)
            {
                main.SwapFocus(false);
                return;
            }

            string currentVfo = radioNumber == 1
                ? cdata.Radio1_ActiveVFO
                : cdata.Radio2_ActiveVFO;
            string targetVfo = String.Equals(currentVfo, "A", StringComparison.OrdinalIgnoreCase)
                ? "B"
                : "A";

            CATCommon radio = comMain.RadioObject(radioNumber);
            if (radio == null)
            {
                main.SetMainStatusText(String.Format(
                    "Toggle VFO: CAT radio {0} is not available.", radioNumber));
                return;
            }
            if (!radio.IsVFOBSupported())
            {
                main.SetMainStatusText(String.Format(
                    "Toggle VFO: Radio {0} does not report VFO B support.", radioNumber));
                return;
            }

            try
            {
                // SelectVFO is the public operation exposed by DXLog's common
                // radio abstraction. Updating ContestData afterwards raises
                // ActiveVFOChanged, making DXLog restore the matching logging
                // context (including a callsign prepared on inactive VFO B).
                radio.SelectVFO(targetVfo);
                if (radioNumber == 1)
                    cdata.Radio1_ActiveVFO = targetVfo;
                else
                    cdata.Radio2_ActiveVFO = targetVfo;

                main.SetMainStatusText(String.Format(
                    "Radio {0}: VFO {1} active.", radioNumber, targetVfo));
            }
            catch (Exception ex)
            {
                main.SetMainStatusText(String.Format(
                    "Toggle VFO: Radio {0} switch failed: {1}", radioNumber, ex.Message));
            }
        }

        private static int GetTargetRadio(FrmMain main, ContestData cdata)
        {
            if (main.Modifiers != null && main.Modifiers.TwoKeyboards)
            {
                if (main.Modifiers.IsKeyboard1) return 1;
                if (main.Modifiers.IsKeyboard2) return 2;
            }

            return cdata.FocusedRadio;
        }
    }
}
