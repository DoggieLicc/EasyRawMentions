using System;
using System.Collections;
using System.Collections.Generic;

using Game.Simulation;
using Services;
using Server.Shared.Info;
using Mentions;
using Mentions.UI;
using BMG.UI;

using UnityEngine;
using HarmonyLib;
using SML;


namespace EasyRawMentions
{
    [SML.Mod.SalemMod]
    public class EasyRawMentions {
        public static List<char> mentionChars = new List<char> { '#', '&', '%', '@'};

        public void Start() {
            try {
                Harmony.CreateAndPatchAll(typeof(EasyRawMentions));
            }
            catch (Exception e) {
                Console.WriteLine(e.Message);
            }
            Console.WriteLine("common foxfox W");
        }
    }

    [HarmonyPatch(typeof(MentionPanel), "HandleClick")]
    class HandleClick_Patch
    {
        public static bool Prefix(MentionInfo mentionInfo, ref MentionPanel __instance)
        {
            if (!(
                Input.GetKey(KeyCode.LeftControl) ||
                Input.GetKey(KeyCode.RightControl)
            )) return true;

            bool isRoleMention = (mentionInfo.mentionInfoType == MentionInfo.MentionInfoType.ROLE);

            bool usePlayerFactionFlag = (isRoleMention && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)));
            
            bool addFancyUISymbolSetting = ModSettings.GetBool("Roles: Open FancyUI Faction Override");
            bool addFancyUISymbolFlag = (isRoleMention && addFancyUISymbolSetting && !usePlayerFactionFlag);

            bool roleSetCaretAndCommaSetting = ModSettings.GetBool("Roles: Add comma & set cursor");
            bool roleSetCaretAndCommaFlag = (roleSetCaretAndCommaSetting && isRoleMention && !addFancyUISymbolFlag && !usePlayerFactionFlag);

            BMG_InputField inputField = __instance.inputField;
            MentionsProvider mentionsProvider = __instance.mentionsProvider;

            int oldCaretPos = inputField.caretPosition;
            int stringPosition = (int)Traverse.Create(inputField).Field("m_StringPosition").GetValue();
            string rawMentionText = mentionInfo.encodedText;

            Debug.Log("Carret Position: " + oldCaretPos);
            Debug.Log("String Position: " + stringPosition);

            int charCounter = 0;

            for (int i = stringPosition; i > 0; i--)
            {
                char foundChar = inputField.text[i - 1];
                charCounter++;
                if (EasyRawMentions.mentionChars.Contains(foundChar)) break;
            }

            Debug.Log("charcounter: " + charCounter);

            if (usePlayerFactionFlag)
            {
                GameSimulation gameSimulation = Traverse.Create(Service.Game.Sim).Field("_gameSimulation").GetValue() as GameSimulation;
                if (gameSimulation != null)
                {
                    PlayerIdentityData myIdentity = gameSimulation.myIdentity;
                    int myFactionId = (int)myIdentity.faction;
                    Debug.Log("MY FACTION: " + myIdentity.faction);
                    if (myFactionId > 0)
                    {
                        rawMentionText = rawMentionText.Insert(rawMentionText.Length - 2, "," + myFactionId);
                    }
                    rawMentionText = mentionsProvider.DecodeText(rawMentionText) + " ";
                }
            }

            if (addFancyUISymbolFlag)
            {
                rawMentionText = mentionsProvider.DecodeText(rawMentionText) + "$";
            }

            if (roleSetCaretAndCommaFlag)
            {
                rawMentionText = rawMentionText.Insert(rawMentionText.Length - 2, ",");
            }

			inputField.text = inputField.text.Remove(stringPosition - charCounter, charCounter);
			inputField.text = inputField.text.Insert(stringPosition - charCounter, rawMentionText);
			inputField.caretPosition += mentionInfo.encodedText.Length;

            if (roleSetCaretAndCommaFlag)
            {
                inputField.caretPosition = oldCaretPos + rawMentionText.Length - charCounter - 2;
            } else
            {
                inputField.caretPosition = oldCaretPos + rawMentionText.Length - charCounter;
            }

            return false;
        }
    }
}
