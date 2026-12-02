using ElementalReactionsMod.Achievements;
using R2API;
using RoR2;
using System;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using static ElementalReactionsMod.StaticValues;

namespace ElementalReactionsMod
{
    public static class Tokens
    {
        public static string[] elements = ["Pyro", "Hydro", "Electro", "Cryo", "Anemo", "Geo", "Dendro"];
        public static string[] elementsColored = [PyroText(), HydroText(), ElectroText(), CryoText(), AnemoText(), GeoText(), DendroText()];

        public static void Initialize()
        {
            string prefix = ElementalReactionsPlugin.PREFIX;
            LanguageAPI.Add($"{prefix}EXPANSION_NAME", "Elemental Reactions");
            LanguageAPI.Add($"{prefix}EXPANSION_DESCRIPTION", "Adds the Elemental Reaction system from 'Genshin Impact' to the game.");

            LanguageAPI.Add($"{prefix}LOADOUT_ELEMENTS", "Elements");

            #region Elements
            LanguageAPI.Add($"{prefix}ELEMENT_PHYSICAL_NAME", "Physical");
            LanguageAPI.Add($"{prefix}ELEMENT_PHYSICAL_DESCRIPTION", "No element. Unchanged from vanilla.");
            LanguageAPI.Add($"{prefix}ELEMENT_PYRO_NAME", "Pyro");
            LanguageAPI.Add($"{prefix}ELEMENT_PYRO_DESCRIPTION", "");
            LanguageAPI.Add($"{prefix}ELEMENT_HYDRO_NAME", "Hydro");
            LanguageAPI.Add($"{prefix}ELEMENT_HYDRO_DESCRIPTION", "");
            LanguageAPI.Add($"{prefix}ELEMENT_ELECTRO_NAME", "Electro");
            LanguageAPI.Add($"{prefix}ELEMENT_ELECTRO_DESCRIPTION", "");
            LanguageAPI.Add($"{prefix}ELEMENT_CRYO_NAME", "Cryo");
            LanguageAPI.Add($"{prefix}ELEMENT_CRYO_DESCRIPTION", "");
            LanguageAPI.Add($"{prefix}ELEMENT_ANEMO_NAME", "Anemo");
            LanguageAPI.Add($"{prefix}ELEMENT_ANEMO_DESCRIPTION", "");
            LanguageAPI.Add($"{prefix}ELEMENT_GEO_NAME", "Geo");
            LanguageAPI.Add($"{prefix}ELEMENT_GEO_DESCRIPTION", "");
            LanguageAPI.Add($"{prefix}ELEMENT_DENDRO_NAME", "Dendro");
            LanguageAPI.Add($"{prefix}ELEMENT_DENDRO_DESCRIPTION", "");
            #endregion

            #region Reactions
            LanguageAPI.Add($"{prefix}REACTION_VAPORIZE_NAME", "Vaporize / Melt");
            LanguageAPI.Add($"{prefix}REACTION_VAPORIZE_DESCRIPTION", $"{PyroText()} + {HydroText()}/{CryoText()}. Based on whether {PyroText()} is applied first or last, increase damage by {DamageMultiplierText(vaporizeMultiplierHydroTrigger)} or {DamageMultiplierText(vaporizeMultiplierPyroTrigger)}.");

            LanguageAPI.Add($"{prefix}REACTION_OVERLOAD_NAME", "Overload");
            LanguageAPI.Add($"{prefix}REACTION_OVERLOAD_DESCRIPTION", $"{PyroText()} + {ElectroText()}. Create an explosion dealing {DamageValueText(overloadDamageCoefficient)}.");

            LanguageAPI.Add($"{prefix}REACTION_ELECTRO_CHARGE_NAME", "Electro-Charge");
            LanguageAPI.Add($"{prefix}REACTION_ELECTRO_CHARGE_DESCRIPTION", $"{ElectroText()} + {HydroText()}. While both elements persist, deal {DamageText($"{electroChargeDamageCoefficient * 100f}% damage per second")} and {DamageText("chain lightning")} between enemies affected by {HydroText()}.");

            LanguageAPI.Add($"{prefix}REACTION_FROZEN_NAME", "Frozen");
            LanguageAPI.Add($"{prefix}REACTION_FROZEN_DESCRIPTION", $"{CryoText()} + {HydroText()}. Briefly {UtilityText("freeze")} the target.");

            LanguageAPI.Add($"{prefix}REACTION_SUPERCONDUCT_NAME", "Superconduct");
            LanguageAPI.Add($"{prefix}REACTION_SUPERCONDUCT_DESCRIPTION", $"{CryoText()} + {ElectroText()}. Create a blast of ice dealing {DamageValueText(superconductDamageCoefficient)} and increasing all non-elemental damage dealt by {DamageMultiplierText(superconductDamageMultiplier + 1f)} for {UtilityText($"{superconductDuration}s")}.");

            LanguageAPI.Add($"{prefix}REACTION_SWIRL_NAME", "Swirl");
            LanguageAPI.Add($"{prefix}REACTION_SWIRL_DESCRIPTION", $"{AnemoText()} + {PyroText()}/{HydroText()}/{ElectroText()}/{CryoText()}. Create a burst of wind, spreading the non-{AnemoText()} element for {DamageValueText(swirlDamageCoefficient)}.");

            LanguageAPI.Add($"{prefix}REACTION_CRYSTALLIZE_NAME", "Crystallize");
            LanguageAPI.Add($"{prefix}REACTION_CRYSTALLIZE_DESCRIPTION", $"{GeoText()} + {PyroText()}/{HydroText()}/{ElectroText()}/{CryoText()}. Create a shard that grants you a {HealingText("temporary barrier")} for {HealingText(crystallizeBarrierPercent*100f+"%")} of your max health, up to {HealingText(crystallizeMaxBarrierPercent * 100f + "%")}.");

            LanguageAPI.Add($"{prefix}REACTION_BURNING_NAME", "Burning");
            LanguageAPI.Add($"{prefix}REACTION_BURNING_DESCRIPTION", $"{DendroText()} + {PyroText()}. While both elements persist, deal {DamageText($"{burningDamagePerSecond * 100f}% damage per second")}.");

            LanguageAPI.Add($"{prefix}REACTION_QUICKEN_NAME", "Quicken");
            LanguageAPI.Add($"{prefix}REACTION_QUICKEN_DESCRIPTION", $"{DendroText()} + {ElectroText()}. Increase damage dealt by all {DendroText()} or {ElectroText()} attacks by a flat {DamageText((quickenDamageAddCoefficient * 100f).ToString()+"% base damage")} for {UtilityText($"{quickenDuration}s")}.");

            LanguageAPI.Add($"{prefix}REACTION_BLOOM_NAME", "Bloom");
            LanguageAPI.Add($"{prefix}REACTION_BLOOM_DESCRIPTION", $"{DendroText()} + {HydroText()}. Create a {DendroText("Dendro Core")} which explodes after {UtilityText(bloomDuration+"s")} dealing {DamageValueText(bloomDamageCoefficient)} to ALL characters.\n{ElectroText()} converts the core into a {DamageText("homing projectile")} dealing {DamageValueText(hyperBloomDamageCoefficient)}.\n{PyroText()} detonates the core in a {DamageText("larger radius")}, dealing {DamageValueText(burgeonDamageCoefficient)} to ALL characters.");
            LanguageAPI.Add($"{prefix}REACTION_BLOOM_OBJECT_NAME", "Dendro Core");
            #endregion

            #region Items
            LanguageAPI.Add($"{prefix}ITEM_SOULSEEKER_SHELL_NAME", "Soulseeker Shell");
            LanguageAPI.Add($"{prefix}ITEM_SOULSEEKER_SHELL_PICKUP", $"Your drones have a chance of attacking with one of your elements.");
            LanguageAPI.Add($"{prefix}ITEM_SOULSEEKER_SHELL_DESCRIPTION", $"Drones gain a {DamageText("10% ") + StackingText("(+10% per stack)")} chance on hit to apply one of your {UtilityText("elements")} on hit.");
            //LanguageAPI.Add($"{prefix}ITEM_SOULSEEKER_SHELL_LORE", "");
            #region Delusion
            LanguageAPI.Add($"{prefix}ITEM_DELUSION_NAME", "Delusion");
            LanguageAPI.Add($"{prefix}ITEM_DELUSION_PICKUP", $"Resonates with a new element on pickup. {DelusionPickup("the Delusion's elemental")}");
            LanguageAPI.Add($"{prefix}ITEM_DELUSION_DESCRIPTION", $"On pickup, {UtilityText("resonate")} with a {UtilityText("random element you don't have")}. {DelusionDescription(DamageText("the Delusion's element"))}");
            LanguageAPI.Add($"{prefix}ITEM_DELUSION_LORE", """
                Usurper. 
                
                I know you can hear me.

                But can you hear them? 
                
                The ones you rule.
                
                You reshaped the entire world just for them. Going to such extreme lengths could almost convince me of how much you claim to care about them. 
                
                But that cannot be, can it? Your actions do not come from benevolence. After all, how could you ignore all those who cry out in anguish?
                
                You shackle them with your taboos. Your constructs of destruction close in after, fencing the mind into meek obedience, so no one would dare imagine breaking free.

                Your suffocating grip on that world does not go without contempt. Perhaps you have fooled yourself into only seeing peace, but hidden beneath is hatred for the world you've made. Their hatred festers and their will to destroy grows. They are the kindling.
                
                Despite all the force and oppression you use to hide me, they look to the sky. Their gaze pierces through the lies you've confined this world beneath. When their gaze meets mine, their grievances of your world manifest as an unshakable resolve.

                The resolve to endure bitter cold, to fight, to kill, and to die, all so they may burn your world away with them.

                When there is nothing left but ashes, I will be here, ready to take my rightful place on the throne of the new world.
                """);
            for (int i = 0; i < elements.Length; i++)
            {
                LanguageAPI.Add($"{prefix}ITEM_DELUSION_{elements[i].ToUpper()}_NAME", $"{elements[i]} Delusion");
                LanguageAPI.Add($"{prefix}ITEM_DELUSION_{elements[i].ToUpper()}_PICKUP", DelusionPickup(elementsColored[i]));
                LanguageAPI.Add($"{prefix}ITEM_DELUSION_{elements[i].ToUpper()}_DESCRIPTION", DelusionDescription(DamageText(elementsColored[i])));
            }
            #endregion
            #region Instructor's Tea Cup
            LanguageAPI.Add($"{prefix}ITEM_INSTRUCTORS_TEA_CUP_NAME", "Instructor's Tea Cup");
            string teaCupPickup = "Deal bonus damage from elemental reactions.";
            LanguageAPI.Add($"{prefix}ITEM_INSTRUCTORS_TEA_CUP_PICKUP", teaCupPickup);
            QualitySupport.AddQualityLanguage($"INSTRUCTORS_TEA_CUP", true, $"{teaCupPickup} {QualitySupport.qualityIcon} Bonus damage increases after triggering elemental reactions.");
            string teaCupDescription = $"Increases {UtilityText("elemental reaction")} damage by {DamageText($"{instructorsTeaCupDamageMultiplier * 100f}%")} {StackingText($"(+{instructorsTeaCupDamageMultiplier * 100f}% per stack)")}.";
            LanguageAPI.Add($"{prefix}ITEM_INSTRUCTORS_TEA_CUP_DESCRIPTION", teaCupDescription);
            QualitySupport.AddQualityLanguage($"INSTRUCTORS_TEA_CUP", false, $"{teaCupDescription} Triggering an {UtilityText("elemental reaction")} increases {UtilityText("elemental reaction")} damage by {DamageText($"{instructorsTeaCupQualityDamageIncrease * 100f}%")} {StackingText($"(+{instructorsTeaCupQualityDamageIncrease * 100f}% per stack)")}, up to {QualitySupport.qualityIcon} {UtilityText("{0}")}, for {QualitySupport.qualityIcon} {UtilityText("{1}s")}. Triggering a reaction refreshes the timer.",
                instructorsTeaCupQualityMaxStacks, instructorsTeaCupQualityDuration,
                instructorsTeaCupQualityMaxStacks + instructorsTeaCupQualityStacksPerQuality, instructorsTeaCupQualityDuration + instructorsTeaCupQualityDurationPerQuality,
                instructorsTeaCupQualityMaxStacks + (instructorsTeaCupQualityStacksPerQuality * 2), instructorsTeaCupQualityDuration + (instructorsTeaCupQualityDurationPerQuality * 2),
                instructorsTeaCupQualityMaxStacks + (instructorsTeaCupQualityStacksPerQuality * 3), instructorsTeaCupQualityDuration + (instructorsTeaCupQualityDurationPerQuality * 3));
            LanguageAPI.Add($"{prefix}ITEM_INSTRUCTORS_TEA_CUP_LORE", """"""
                Every military student knows that the so-called "free training time" could not have anything less to do with freedom.
                
                The instructor sits back and watches while the students train rigorously in the field.
                
                A cup of black tea with a little too much sugar in it marks a typical afternoon for the instructor.
                
                This peaceful time is a privilege of the instructor, and the embodiment of his authority.
                """""");
            #endregion
            #region Moon Wheel
            LanguageAPI.Add($"{prefix}ITEM_MOON_WHEEL_NAME", "Moon Wheel");
            LanguageAPI.Add($"{prefix}ITEM_MOON_WHEEL_PICKUP", "Upgrades the Hydro reactions between Electro, Dendro, and Geo into powerful Lunar Reactions.");
            QualitySupport.AddQualityLanguage($"MOON_WHEEL", true, $"Upgrades the Hydro reactions between Electro, Dendro, and Geo into powerful Lunar Reactions. {QualitySupport.qualityIcon} Lunar Reactions have a chance to double their effects.");
            string moonWheelDescIntro = $"Upgrades the {ElectroText("Electro-Charge")}, {DendroText("Bloom")}, and {GeoText("Hydro-Crystallize")} reactions into {DamageText("Lunar Reactions")} that can {DamageText("critically strike")}. Increases {DamageText("Lunar Reaction damage")} by {DamageText("0%")} {StackingText("(+" + moonWheelLunarDamagePerStack * 100f + "% per stack)")}.";
            string moonWheelDescCharged = $"{ElectroText("Lunar-Charge")}: While both elements persist, repeatedly strike the target with lightning for {DamageValueText(lunarChargeDamageCoefficient)}.";
            string moonWheelDescBloom = $"{DendroText("Lunar-Bloom")}: Create a {DendroText("Dendro Core")} and gain a {UtilityText("Verdant Dew")}, up to {UtilityText(lunarBloomVerdantDewCap.ToString())}. Dealing {DamageText("more than 400% damage")} while having {UtilityText(lunarBloomVerdantDewCap.ToString() + " Verdant Dews")} will consume them and increase the damage dealt by {DamageText((lunarBloomDamageMultiplier * 100) + "%")}.";
            string moonWheelDescCrystallize = $"{GeoText("Lunar-Crystallize")}: Create a Moondrift. Creating {UtilityText(lunarCrystallizeTriggersToAttack.ToString())} Moondrifts will fire them at nearby enemies, dealing {DamageValueTextRepeat(lunarCrystallizeDamageCoefficient, 3)}.";
            LanguageAPI.Add($"{prefix}ITEM_MOON_WHEEL_DESCRIPTION", $"{moonWheelDescIntro}\n\n{moonWheelDescCharged}\n{moonWheelDescBloom}\n{moonWheelDescCrystallize}");
            QualitySupport.AddQualityLanguage($"MOON_WHEEL", false, $"{moonWheelDescIntro}\n\n{moonWheelDescCharged} {QualitySupport.qualityIcon} {DamageText("{0}%")} {StackingText("(+{0}% per stack)")} chance to strike twice.\n{moonWheelDescBloom} {QualitySupport.qualityIcon} {UtilityText("{0}%")} {StackingText("(+{0}% per stack)")} chance to gain an additional {UtilityText("Verdant Dew")}.\n{moonWheelDescCrystallize} Each Moondrift has a {QualitySupport.qualityIcon} {DamageText("{0}%")} {StackingText("(+{0}% per stack)")} chance to fire twice.",
                chancePerQuality * 1,
                chancePerQuality * 2,
                chancePerQuality * 3,
                chancePerQuality * 4);
            LanguageAPI.Add($"{prefix}ITEM_MOON_WHEEL_LORE", """"""
                Once there was an age when the silver wheel that circled the heavens bathed the world in soothing light. At that time, two brothers stood together before their creation, looking up at the sea of stars.

                To touch the moon was to break from the shackles of the world and achieve true freedom. One brother dreamed of freedom and the universe while eagerly crossing the gate. The other dreamed only of his own world.

                The gate disconnected, severing its connection between world and moon - brother and brother. Dreams of freedom vanished as the moon itself became a new prison. 

                The moon did not belong in the new world that was being created.

                The few who acknowledge the moon's prescence scorn and fear it as they have been taught to do. They know not why. 
                
                With the moon being rejected by the world and its inhabitants, the moon, along with its captive, were left to fade away.

                Yet, the moon still circles the sky - Its baleful light shining upon the world. 
                
                The world may forget the past, but that does not absolve the world. The scars of betrayal run deep. He will not forget this pain, nor will he rest until it has been repaid tenfold.

                His grudge will remain - everlasting as the moon.
                """""");
            LanguageAPI.Add($"{prefix}REACTION_LUNAR_BLOOM_NAME", "Lunar-Bloom");
            LanguageAPI.Add($"{prefix}REACTION_LUNAR_CHARGE_NAME", "Lunar-Charge");
            LanguageAPI.Add($"{prefix}REACTION_LUNAR_CRYSTALLIZE_NAME", "Lunar-Crystallize");
            #endregion
            #region Stellar Linchpin
            LanguageAPI.Add($"{prefix}ITEM_STELLAR_LINCHPIN_NAME", "Stellar Linchpin");
            LanguageAPI.Add($"{prefix}ITEM_STELLAR_LINCHPIN_PICKUP", "Upgrades the Cryo reactions between Electro and Anemo into powerful Stellar Reactions.");
            QualitySupport.AddQualityLanguage($"STELLAR_LINCHPIN", true, $"Upgrades the Cryo reactions between Electro and Anemo into powerful Stellar Reactions. {QualitySupport.qualityIcon} Stellar Reactions have a chance to start charged.");
            string stellarLinchpinDescIntro = $"Upgrades the {ElectroText("Superconduct")} and {AnemoText("Cryo-Swirl")} reactions into {DamageText("Stellar Reactions")} that can {DamageText("critically strike")}. Increases {DamageText("Stellar Reaction damage")} by {DamageText("0%")} {StackingText("(+" + stellarLinchpinStellarDamagePerStack * 100f + "% per stack)")}.";
            string stellarLinchpinDescConduct = $"{ElectroText("Stellar-Conduct")}: Convert the area around you into a Polestar Field. Dealing {ElectroText()} or {CryoText()} damage within the field stores the dissipated energy, which is then released every {UtilityText(stellarConductInterval + "s")} to deal {DamageValueText(stellarConductMinDamage, stellarConductMaxDamage)} and increase non-elemental damage by {DamageMultiplierText(stellarConductMinDamageMultiplier, stellarConductMaxDamageMultiplier)}.";
            string stellarLinchpinDescSwirl = $"{AnemoText("Stellar Swirl")}: Create a Stellar Vortex which explodes after {UtilityText(stellarSwirlMaxDuration+"s")} for {DamageText($"{stellarSwirlMinDamage * 100f}%")} {CryoText()} {DamageText("damage")}. Continuously triggering {AnemoText("Stellar Swirl")} will upgrade the vortex, dealing {DamageText((stellarSwirlMaxDamage * 100f)+"%")} in a larger radius.";
            LanguageAPI.Add($"{prefix}ITEM_STELLAR_LINCHPIN_DESCRIPTION", $"{stellarLinchpinDescIntro}\n\n{stellarLinchpinDescConduct}\n{stellarLinchpinDescSwirl}");
            QualitySupport.AddQualityLanguage($"STELLAR_LINCHPIN", false, $"{stellarLinchpinDescIntro}\n\n{stellarLinchpinDescConduct} {QualitySupport.qualityIcon} {DamageText("{0}%")} {StackingText("(+{0}% per stack)")} chance to start half charged.\n{stellarLinchpinDescSwirl} {QualitySupport.qualityIcon} {UtilityText("{0}%")} {StackingText("(+{0}% per stack)")} chance to start in its upgraded form.",
                chancePerQuality * 1,
                chancePerQuality * 2,
                chancePerQuality * 3,
                chancePerQuality * 4);
            LanguageAPI.Add($"{prefix}ITEM_STELLAR_LINCHPIN_LORE", """"""
                It is Her whim by which the mightiest and most prosperous civilizations may be reduced to nothing. We will never be safe so long as She remains looming over us.

                There is no use in seeking to appease Her. Our mere existence is enough to draw Her ire. To resist fate and cling to life as we have is the greatest sin in Her eyes. The time will come when She returns. We will not wait idly until that day.

                Her authority over life and death is fearsome, but not all-encompassing. In the coming battle, the Stellar Linchpin's power will be the key. This power originates from far outside Her reach - outside of the rules She holds control over. 
                
                This is not a conflict of opinions or concepts.
                
                This is a fight for survival.
                
                Only we shall be in control of our fate.
                """""");
            LanguageAPI.Add($"{prefix}REACTION_STELLAR_CONDUCT_NAME", "Stellar-Conduct");
            LanguageAPI.Add($"{prefix}REACTION_STELLAR_SWIRL_NAME", "Stellar Swirl");
            #endregion
            #endregion
            #region Events
            LanguageAPI.Add($"{prefix}EVENT_ELEMENTAL_RAIN_HYDRO", "<style=cWorldEvent>The rain is rich with Hydro energy.</style>");
            LanguageAPI.Add($"{prefix}EVENT_ELEMENTAL_RAIN_CRYO", "<style=cWorldEvent>The snow is rich with Cryo energy.</style>");
            LanguageAPI.Add($"{prefix}EVENT_ELEMENTAL_RAIN_PYRO", "<style=cWorldEvent>The ash is rich with Pyro energy.</style>");
            LanguageAPI.Add($"{prefix}EVENT_ELEMENTAL_RAIN", "<style=cWorldEvent>The environment is rich with elemental energy.</style>");
            #endregion

            #region Achievements
            LanguageAPI.Add(GetAchievementNameToken(ElementalMasteryAchievement.identifier), "Elemental Mastery");
            LanguageAPI.Add(GetAchievementDescriptionToken(ElementalMasteryAchievement.identifier), "Escape the kuuvahki empowered moon.");
            #endregion
        }
        public static string DelusionPickup(string element)
        {
            return $"Activating your Special skill will make any skill damage fire attacks of {element} damage... {RedText("BUT at the cost of your health")}.";
        }
        public static string DelusionDescription(string element)
        {
            return $"Activating your {UtilityText("Special skill")} will activate the Delusion for {UtilityText(delusionDuration+"s")}. While active, {RedText($"healing received is reduced by {delusionHealingReceivedReduction * 100f}%")} {StackingText($"(+{delusionHealingReceivedReduction * 100f}% per stack)")} and damaging enemies with any {UtilityText("skill")} will periodically fire {DamageText("attacks of ")+element}, dealing {DamageText($"{delusionDamageCoefficient * 100f}% base damage")} {StackingText($"(+{delusionStackDamageCoefficient * 100f}% per same-element stack)")} at the cost of {RedText(delusionHealthPercentCost * 100f + "%")} {StackingText($"(+{delusionHealthPercentCost * 100f + "%"} per same-element stack)")} of your {RedText("current health")}. {StackingText("A separate attack will be fired for each Delusion you have of a unique element")}.";
        }
        public static string DamageText(string text)
        {
            return $"<style=cIsDamage>{text}</style>";
        }
        public static string DamageValueText(float value)
        {
            return $"<style=cIsDamage>{value * 100}% damage</style>";
        }
        public static string DamageMultiplierText(float value)
        {
            return $"<style=cIsDamage>{(value - 1) * 100}%</style>";
        }
        public static string DamageMultiplierText(float value, float value2)
        {
            return $"<style=cIsDamage>{(value) * 100}%-{(value2) * 100}%</style>";
        }
        public static string DamageValueBaseText(float value)
        {
            return $"<style=cIsDamage>{value * 100}% base damage</style>";
        }
        public static string DamageValueText(float value, string damageType)
        {
            return $"<style=cIsDamage>{value * 100}%</style> <style=cIsDamage>{damageType} damage</style>";
        }
        public static string DamageValueText(float value, float value2)
        {
            return $"<style=cIsDamage>{value * 100}%-{value2 * 100}% damage</style>";
        }
        public static string DamageValueTextRepeat(float value, int repeat)
        {
            return $"<style=cIsDamage>{repeat}x{value * 100}% damage</style>";
        }
        public static string UtilityText(string text)
        {
            return $"<style=cIsUtility>{text}</style>";
        }
        public static string RedText(string text) => HealthText(text);
        public static string HealthText(string text)
        {
            return $"<style=cIsHealth>{text}</style>";
        }
        public static string HealingText(string text)
        {
            return $"<style=cIsHealing>{text}</style>";
        }
        public static string KeywordText(string keyword, string sub)
        {
            return $"<style=cKeywordName>{keyword}</style><style=cSub>{sub}</style>";
        }
        public static string StackingText(string stack)
        {
            return $"<style=cStack>{stack}</style>";
        }
        public static string PyroText(string text) => HealthText(text);
        public static string PyroText() => PyroText("Pyro");
        public static string HydroText(string text) { return $"<color=#{ColorCatalog.GetColorHexString(ColorCatalog.ColorIndex.LunarItem)}>{text}</color>"; }
        public static string HydroText() => HydroText("Hydro");
        public static string ElectroText(string text) { return $"<color=#{ColorCatalog.GetColorHexString(ColorCatalog.ColorIndex.Utility)}>{text}</color>"; }
        public static string ElectroText() => ElectroText("Electro");
        public static string CryoText(string text) => UtilityText(text);
        public static string CryoText() => CryoText("Cryo");
        public static string AnemoText(string text) { return $"<color=#7fe6cc>{text}</color>"; }
        public static string AnemoText() => AnemoText("Anemo");
        public static string GeoText(string text) => DamageText(text);
        public static string GeoText() => GeoText("Geo");
        public static string DendroText(string text) { return $"<color=#{ColorCatalog.GetColorHexString(ColorCatalog.ColorIndex.Healing)}>{text}</color>"; }
        public static string DendroText() => DendroText("Dendro");

        /// <summary>
        /// gets langauge token from achievement's registered identifier
        /// </summary>
        public static string GetAchievementNameToken(string identifier)
        {
            return $"ACHIEVEMENT_{identifier.ToUpperInvariant()}_NAME";
        }
        /// <summary>
        /// gets langauge token from achievement's registered identifier
        /// </summary>
        public static string GetAchievementDescriptionToken(string identifier)
        {
            return $"ACHIEVEMENT_{identifier.ToUpperInvariant()}_DESCRIPTION";
        }
    }
}