using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 런타임 다국어 텍스트 제공자.
/// - 시스템 언어 기본값 지원
/// - 선택 언어 저장/복원용 코드 정규화 지원
/// - 키 기반 문자열 + 치환 토큰 지원
/// </summary>
public static class GameLocalization
{
    public const string LanguageAuto = "auto";

    // 출시 언어는 번역이 완료된 한국어·영어만 노출한다.
    // 나머지 언어 테이블은 번역이 완료되면 SelectionOrder/SupportedLanguages/ResolveSystemLanguageCode에 다시 추가한다.
    private static readonly string[] SelectionOrder =
    {
        LanguageAuto,
        "ko",
        "en"
    };

    private static readonly HashSet<string> SupportedLanguages = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "ko",
        "en"
    };

    private static readonly Dictionary<string, string> LanguageDisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { LanguageAuto, "System" },
        { "ko", "한국어" },
        { "en", "English" },
        { "ja", "日本語" },
        { "zh-Hans", "简体中文" },
        { "zh-Hant", "繁體中文" },
        { "es", "Español" },
        { "fr", "Français" },
        { "de", "Deutsch" },
        { "pt", "Português" },
        { "ru", "Русский" },
        { "id", "Bahasa Indonesia" },
        { "th", "ไทย" }
    };

    private static readonly Dictionary<string, Dictionary<string, string>> Translations =
        new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            {
                "en",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "stage_title", "STAGE" },
                    { "settings_title", "Settings" },
                    { "section_game_settings", "Game Settings" },
                    { "section_help_language", "Help & Language" },
                    { "section_recommend_service", "Recommended & Service" },
                    { "section_data_policy", "Data & Policy" },
                    { "label_sound", "Sound" },
                    { "label_vibration", "Vibration" },
                    { "label_effect_level", "Effects" },
                    { "effect_level_full", "Full" },
                    { "effect_level_reduced", "Reduced" },
                    { "effect_level_minimal", "Minimal" },
                    { "menu_help", "Help" },
                    { "menu_language", "Language: {language}" },
                    { "language_select_title", "Select Language" },
                    { "button_rate", "Rate Us" },
                    { "button_remove_ads", "Remove Ads" },
                    { "button_email", "Contact Developer" },
                    { "button_email_short", "Contact" },
                    { "button_reset_data", "Reset Data" },
                    { "button_privacy_policy", "Privacy Policy" },
                    { "button_terms", "Terms of Service" },
                    { "reset_confirm_title", "Warning" },
                    { "reset_confirm_message", "All data will be reset. Continue?" },
                    { "button_cancel", "Cancel" },
                    { "button_reset", "Reset" },
                    { "help_generic_title", "Help" },
                    { "help_generic_description", "Connect tiles and reduce all counts to 0." },
                    { "help_close_button", "Got it!" },
                    { "tutorial_badge_guide", "Guide" },
                    { "tutorial_badge_basic", "Basic Guide" },
                    { "tutorial_badge_new_tile", "New Tile" },
                    { "tutorial_badge_stage_fmt", "STAGE {n}" },
                    { "tutorial_badge_safe", "SAFE" },
                    { "tutorial_badge_now", "NOW!" },
                    { "tutorial_badge_memorize", "LOOK!" },
                    { "tutorial_badge_open", "OPEN!" },
                    { "tutorial_basic_summary", "Connect tiles to bring all numbers to 0." },
                    { "tutorial_basic_live_0", "Drag to a neighbor" },
                    { "tutorial_basic_live_1", "Left tile drops -1" },
                    { "tutorial_basic_live_2", "Keep dragging" },
                    { "tutorial_basic_live_3", "All 0 = Clear!" },
                    { "tutorial_short_circuit_live_0", "Exit with the arrow" },
                    { "tutorial_short_circuit_live_1", "Follow the arrow (→)" },
                    { "tutorial_short_circuit_live_2", "Blocked from arrow side!" },
                    { "tutorial_short_circuit_live_3", "Enter from another side" },
                    { "tutorial_cross_blast_live_0", "Leave the blast tile..." },
                    { "tutorial_cross_blast_live_1", "Cross blast fires!" },
                    { "tutorial_cross_blast_live_2", "Neighbors drop -1" },
                    { "tutorial_cross_blast_live_3", "Entered tile (2) stays safe!" },
                    { "tutorial_fixed_knot_live_0", "Lock = turn to enter (3)" },
                    { "tutorial_fixed_knot_live_1", "Counts down each move" },
                    { "tutorial_fixed_knot_live_2", "Step on it at 1!" },
                    { "tutorial_fixed_knot_live_3", "Unlocked! Miss = fail" },
                    { "tutorial_twin_link_live_0", "Same color & letter = linked" },
                    { "tutorial_twin_link_live_1", "Leave one → link pulse!" },
                    { "tutorial_twin_link_live_2", "Buddy drops -1 too!" },
                    { "tutorial_twin_link_live_3", "Both at 1 = clear together!" },
                    { "tutorial_igniter_live_0", "Hidden tiles start invisible" },
                    { "tutorial_igniter_live_1", "Step on bolt → switch ON!" },
                    { "tutorial_igniter_live_2", "Hidden tiles pop in!" },
                    { "tutorial_igniter_live_3", "Continue on the new path" },
                    { "tutorial_blind_curtain_live_0", "Real count hides behind ?" },
                    { "tutorial_blind_curtain_live_1", "Step on it like normal" },
                    { "tutorial_blind_curtain_live_2", "Hidden count drops -1" },
                    { "tutorial_blind_curtain_live_3", "Clears at 0 as usual" },
                    { "tutorial_blackout_live_0", "Memorize numbers first!" },
                    { "tutorial_blackout_live_1", "Step on moon → lights out!" },
                    { "tutorial_blackout_live_2", "All numbers turn to ?" },
                    { "tutorial_blackout_live_3", "Finish from memory" },
                    { "tutorial_charge_live_0", "Step onto + Charge tile" },
                    { "tutorial_charge_live_1", "Leave the Charge tile..." },
                    { "tutorial_charge_live_2", "Neighbors +1! (not entered/0)" },
                    { "tutorial_charge_live_3", "Come back to clear it" },
                    { "tutorial_portal_live_0", "Locked while tiles remain" },
                    { "tutorial_portal_live_1", "All cleared → Portal opens!" },
                    { "tutorial_portal_live_2", "Step into portal last!" },
                    { "tutorial_portal_live_3", "Clear Phase 2 to win!" },
                    { "tutorial_basic_title", "Basic How-To" },
                    { "tutorial_basic_description", "" },
                    { "tutorial_basic_instructions", "1. Drag to a neighboring tile\n2. Leaving drops count by -1\n3. Clear when all hit 0" },
                    { "tutorial_short_circuit_title", "One-Way Tile" },
                    { "tutorial_short_circuit_description", "Exit only with the arrow." },
                    { "tutorial_short_circuit_instructions", "1. Exit only with the arrow\n2. Cannot enter from arrow side" },
                    { "tutorial_short_circuit_hint_intro", "A one-way tile lets you leave only where the arrow points." },
                    { "tutorial_short_circuit_step_exit", "Step on it, then follow the arrow out." },
                    { "tutorial_short_circuit_step_blocked_entry", "That arrow side is also blocked as an entry side." },
                    { "tutorial_short_circuit_step_follow", "After leaving it, continue from the next tile as usual." },
                    { "tutorial_short_circuit_step_remember", "Remember: exit with the arrow, never enter from the arrow side." },
                    { "tutorial_cross_blast_title", "Cross Blast Tile" },
                    { "tutorial_cross_blast_description", "Leaving drops 4 neighbors by -1." },
                    { "tutorial_cross_blast_instructions", "1. Leaving drops 4 neighbors -1\n2. The tile you enter stays safe" },
                    { "tutorial_cross_blast_step_intro", "Cross Blast affects the four neighboring tiles." },
                    { "tutorial_cross_blast_step_blast", "Step on it and the cross-shaped blast charges." },
                    { "tutorial_cross_blast_step_adjacent", "Nearby tiles lose 1 count." },
                    { "tutorial_cross_blast_step_exclude", "The tile you exit into stays safe from the blast." },
                    { "tutorial_fixed_knot_title", "Order Tile" },
                    { "tutorial_fixed_knot_description", "Step on it right when lock hits 1." },
                    { "tutorial_fixed_knot_instructions", "1. Step on it right when lock hits 1\n2. Missing the turn fails instantly" },
                    { "tutorial_fixed_knot_step_intro", "The number shows the required step order." },
                    { "tutorial_fixed_knot_step_countdown", "As you move, the required order counts down." },
                    { "tutorial_fixed_knot_step_exact", "Step on it exactly when it reaches 1." },
                    { "tutorial_fixed_knot_step_missed", "If the order passes, the stage fails." },
                    { "tutorial_twin_link_title", "Buddy Tile" },
                    { "tutorial_twin_link_description", "Matching color & letter drop together." },
                    { "tutorial_twin_link_instructions", "1. Same color & letter are linked\n2. Leave one, buddy drops -1 too" },
                    { "tutorial_twin_link_step_intro", "Same-colored buddy tiles are connected." },
                    { "tutorial_twin_link_step_leave", "Move away from one buddy tile." },
                    { "tutorial_twin_link_step_pair", "The linked buddy loses 1 count together." },
                    { "tutorial_twin_link_step_together", "Clear buddies together so neither runs out too early." },
                    { "tutorial_igniter_title", "Switch-On Tile" },
                    { "tutorial_igniter_description", "Stepping reveals hidden tiles." },
                    { "tutorial_igniter_instructions", "1. Step on it to reveal hidden tiles\n2. Continue on the newly opened path" },
                    { "tutorial_igniter_step_intro", "Hidden tiles wait in the dark." },
                    { "tutorial_igniter_step_trigger", "Step on the switch-on tile." },
                    { "tutorial_igniter_step_reveal", "Hidden tiles light up and become playable." },
                    { "tutorial_igniter_step_continue", "Continue through the newly opened path." },
                    { "tutorial_blind_curtain_title", "Covered Tile" },
                    { "tutorial_blind_curtain_description", "Normal tile with count hidden as ?." },
                    { "tutorial_blind_curtain_instructions", "1. Normal tile with count hidden as ?\n2. Leaving drops its hidden count -1" },
                    { "tutorial_blind_curtain_step_intro", "The count is hidden behind a question mark." },
                    { "tutorial_blind_curtain_step_unknown", "Step on it even though you cannot see the count." },
                    { "tutorial_blind_curtain_step_normal", "It behaves like a normal tile until it disappears." },
                    { "tutorial_blackout_title", "Blackout Tile" },
                    { "tutorial_blackout_description", "Stepping flips every number to ?." },
                    { "tutorial_blackout_instructions", "1. Stepping flips every number to ?\n2. Memorize the board before stepping" },
                    { "tutorial_blackout_step_intro", "This dark tile hides its own number." },
                    { "tutorial_blackout_step_trigger", "Step on it to trigger blackout." },
                    { "tutorial_blackout_step_flip", "All tile numbers flip into question marks." },
                    { "tutorial_blackout_step_memory", "Use memory to finish the board." },
                    { "snackbar_short_circuit_only_direction", "You can only move {direction}." },
                    { "snackbar_short_circuit_blocked_entry", "You cannot enter from the {direction} side." },
                    { "snackbar_fixed_knot_only_order", "Order tiles can only be entered when their number shows 1. (Now {order})" },
                    { "snackbar_fixed_knot_missed", "Order tiles must be stepped on at the exact move." },
                    { "snackbar_gameover_no_legal_move", "Game over: no legal move from here." },
                    { "snackbar_gameover_unreachable_remaining_tiles", "Game over: the remaining tiles are cut off from here." },
                    { "snackbar_gameover_hidden_untriggerable", "Game over: hidden tiles remain, but no switch can reveal them." },
                    { "snackbar_gameover_short_circuit_blocked", "Game over: the one-way tile blocks every legal path." },
                    { "snackbar_gameover_invalid_current_start", "Game over: this position can no longer continue." },
                    { "snackbar_hint_no_path", "No safe hint path from here." },
                    { "snackbar_hint_no_solution_restart", "No clearable hint from here. Restart the stage." },
                    { "snackbar_hint_solver_timeout", "Hint search took too long. Play a few more moves, then try again." },
                    { "snackbar_hint_lift_at_end", "Lift your finger at the end of the hint, then continue." },
                    { "hint_loading", "Finding a clear hint..." },
                    { "snackbar_idle_hint_bonus_granted", "Free hint granted." },
                    { "snackbar_back_again_to_exit", "Press back again to exit" },
                    { "snackbar_hint_recharging", "Hint is recharging: {time}" },
                    { "snackbar_skip_recharging", "Skip is recharging: {time}" },
                    { "clear_card_title", "Clear!" },
                    { "clear_card_one_stroke", "One-stroke bonus!" },
                    { "clear_card_best", "New best!" },
                    { "clear_card_tap", "Tap to continue" },
                    { "help_free_hint", "Stuck? Zero brought you a free hint!" },
                    { "help_free_skip", "Skip is free on this stage" },
                    { "help_almost", "So close! Only {n} left" },
                    { "portal_phase_chip", "Phase 2!" },
                    { "snackbar_portal_last", "The portal is the last step. Clear every other tile first." },
                    { "tutorial_portal_title", "Portal" },
                    { "tutorial_portal_description", "Enter last to open Phase 2." },
                    { "tutorial_portal_instructions", "1. Clear other tiles, enter portal last\n2. Clear Phase 2 board to win\n3. Failing Phase 2 restarts Phase 1" },
                    { "tutorial_portal_step_intro", "This is a portal." },
                    { "tutorial_portal_step_clear", "Clear the other tiles first." },
                    { "tutorial_portal_step_enter", "Step into the portal last." },
                    { "tutorial_portal_step_phase2", "Phase 2 appears. Clear it too!" },
                    { "lab_title", "LAB" },
                    { "lab_variant_normal", "Classic board" },
                    { "lab_variant_one_stroke", "One stroke · lifting your finger fails" },
                    { "lab_variant_heavy", "Heavy board · big numbers" },
                    { "lab_variant_memory", "Memory · numbers hide soon" },
                    { "lab_clear", "LAB {n} clear!" },
                    { "lab_retry_lifted", "Don't lift your finger!" },
                    { "home_title", "Endless Lab" },
                    { "home_subtitle", "You cleared all 1000 stages.\nTake on boards that never end." },
                    { "home_subtitle_new", "The Endless Lab is open!\nTake on boards that never end." },
                    { "home_lab_button", "Enter the Endless Lab" },
                    { "home_stage_button", "Replay stages" },
                    { "map_back_to_stage", "Back to stage {n}" },
                    { "map_chapter", "Chapter {n}" },
                    { "map_complete", "Complete!" },
                    { "map_continue", "Continue" },
                    { "map_latest", "Latest" },
                    { "map_lab", "Endless Lab" },
                    { "map_locked_hint", "Clear the earlier stage first" },
                    { "switch_on", "ON" },
                    { "switch_off", "OFF" },
                    { "splash_loading", "Loading" },
                    { "challenge_label", "Challenge" },
                    { "challenge_done", "Challenge complete!" },
                    { "challenge_one_stroke", "Finish in one stroke" },
                    { "challenge_end_marked", "Finish on the star tile" },
                    { "challenge_flawless", "No fails, no undo" },
                    { "fever_title", "FEVER" },
                    { "fever_banner", "FEVER TIME!" },
                    { "fever_result_title", "Fever over!" },
                    { "fever_result_sub", "{pops} pops · +{hints} hint" },
                    { "fever_skip_blocked", "Skip is off during Fever." },
                    { "fail_badge_fixed_knot", "Missed!" },
                    { "fail_badge_unreachable", "Isolated!" },
                    { "fail_badge_hidden", "Locked!" },
                    { "fail_badge_short_circuit", "Blocked!" },
                    { "fail_badge_lifted", "Lifted!" },
                    { "fail_badge_blocked", "Stuck!" },
                    { "boss_stage_title_fmt", "BOSS" },
                    { "boss_stage_announce", "Chapter {n} Boss Stage!" },
                    { "boss_chapter_clear_title", "Chapter {n} Complete!" },
                    { "boss_reward_hint", "+1 Free Hint!" },
                    { "lab_unlocked_chip", "Endless Lab Unlocked! Try it on the Map" },
                    { "map_lab_locked_fmt", "Lab · Stage {n}" },
                    { "daily_badge", "DAILY PUZZLE" },
                    { "daily_title", "Daily Puzzle" },
                    { "daily_hud_title", "DAILY" },
                    { "daily_streak_fmt", "{n}-day stamp streak" },
                    { "daily_best_fmt", "Best {n}d" },
                    { "daily_milestone_fmt", "{d}-day streak: +{h} Hint ({r}d left)" },
                    { "daily_today_section", "Today's 3-Tier Challenge" },
                    { "daily_date_section_fmt", "{m}/{d} Puzzles" },
                    { "daily_tier_easy", "Easy" },
                    { "daily_tier_medium", "Medium" },
                    { "daily_tier_hard", "Hard" },
                    { "daily_tier_easy_sub", "1 Special" },
                    { "daily_tier_medium_sub", "2 Specials" },
                    { "daily_tier_hard_sub", "3 Specials" },
                    { "daily_cleared", "Done ✓" },
                    { "daily_replay", "Replay" },
                    { "daily_play", "Play" },
                    { "daily_month_fmt", "{y} · {m}" },
                    { "daily_month_stamps_fmt", "Month Stamps {n} / {t}" },
                    { "daily_weekdays", "S,M,T,W,T,F,S" },
                    { "daily_clear_title", "Daily Clear!" },
                    { "daily_stamp_earned", "Today's calendar stamp earned!" },
                    { "daily_stamp_badge", "Stamp Earned!" },
                    { "daily_streak_reward_fmt", "{d}-day Streak! +{h} Hint" },
                    { "collection_badge", "COLLECTION" },
                    { "collection_title", "Trophies & Tiles" },
                    { "collection_tab_trophies", "Stats · Trophies" },
                    { "collection_tab_tiles", "Tile Guide" },
                    { "stat_total_stars", "Total Stars" },
                    { "stat_highest_stage", "Best Stage" },
                    { "stat_best_streak", "Best Streak" },
                    { "stat_boss_fmt", "Boss {n}/50" },
                    { "stat_daily_play", "Daily · Time" },
                    { "stat_daily_fmt", "{n}d" },
                    { "collection_achievements_header", "Achievements" },
                    { "compendium_hint", "Tap any discovered tile to view its animated guide" },
                    { "compendium_locked_fmt", "Appears at Stage {n}" },
                    { "ach_clear_stage_10", "Clear Stage 10" },
                    { "ach_clear_stage_100", "Clear Stage 100" },
                    { "ach_clear_stage_500", "Clear Stage 500" },
                    { "ach_clear_stage_1000", "Master All 1000 Stages" },
                    { "ach_no_hint_clear_10", "10 No-Hint Clears" },
                    { "ach_no_hint_clear_100", "100 No-Hint Clears" },
                    { "ach_first_try_clear_10", "10 First-Try Clears" },
                    { "ach_first_try_clear_100", "100 First-Try Clears" },
                    { "ach_clear_streak_10", "10 Clear Streak" },
                    { "ach_clear_streak_50", "50 Clear Streak" },
                    { "ach_no_reset_clear_streak_10", "10 Flawless Streak" },
                    { "ach_no_reset_clear_streak_50", "50 Flawless Streak" },
                    { "ach_total_play_time_1h", "Play for 1 Hour" },
                    { "ach_total_play_time_10h", "Play for 10 Hours" },
                    { "ach_total_retries_50", "50 Retries" },
                    { "ach_total_gameovers_50", "50 Game Overs" },
                    { "ach_heart_depleted_1", "First Heart Depletion" },
                    { "snackbar_stage_stars", "Clear!  {stars}" },
                    { "snackbar_stage_stars_one_stroke", "Clear!  {stars}   One-stroke bonus!" },
                    { "tutorial_charge_title", "Charge Tile" },
                    { "tutorial_charge_description", "Leaving adds +1 to 4 neighbors." },
                    { "tutorial_charge_instructions", "1. Leaving adds +1 to 4 neighbors\n2. Entered & 0 tiles stay unchanged" },
                    { "tutorial_charge_step_intro", "This is a charge tile." },
                    { "tutorial_charge_step_enter", "Step onto the charge tile." },
                    { "tutorial_charge_step_charge", "Leaving it charged the neighbor: +1." },
                    { "tutorial_charge_step_return", "Come back to clear the charged tile." },
                    { "snackbar_undo_unavailable", "Nothing to undo right now." },
                    { "snackbar_heart_first_loss", "Hearts only drop when you get stuck. Reset and Undo are free." },
                    { "heart_wait_button_waiting", "Free refill in {time}" },
                    { "heart_wait_button_ready", "Claim Free Refill" },
                    { "heart_status_offline", "No internet connection. Wait for the free refill." },
                    { "heart_status_load_failed_retrying", "Couldn't load the ad. Retrying automatically..." },
                    { "snackbar_skip_final_stage", "The final stage can't be skipped." },
                    { "snackbar_skip_confirm", "Tap Skip again to skip this stage." },
                    { "snackbar_assist_ad_unavailable", "Ad isn't ready yet. Free charge in {time}." },
                    { "snackbar_assist_ad_offline", "No internet connection. Free charge in {time}." },
                    { "direction_left", "left" },
                    { "direction_right", "right" },
                    { "direction_up", "up" },
                    { "direction_down", "down" },
                    { "tutorial_hint_connect", "Start from the left tile and connect a path." },
                    { "tutorial_step_start", "Start on the left" },
                    { "tutorial_step_left", "Left tile count -1" },
                    { "tutorial_step_center", "Center tile count -1" },
                    { "tutorial_step_right", "Right tile count -1" },
                    { "tutorial_step_clear", "Remaining count 0: Stage Clear!" },
                    { "heart_rewarded_title", "You're out of hearts" },
                    { "heart_rewarded_message", "Watch an ad to refill 5 hearts now, or wait a moment for a free refill." },
                    { "heart_rewarded_hint", "Reward: 5 hearts + instant restart" },
                    { "heart_rewarded_button", "Watch Ad to Refill 5 Hearts" },
                    { "heart_session_title", "Free Heart Refill" },
                    { "heart_session_message", "You've played for {minutes} minutes. Get 5 hearts for free." },
                    { "heart_session_hint", "Reward: 5 hearts + instant restart (no ad)" },
                    { "heart_session_button", "Claim Free Refill" },
                    { "heart_status_session_reward", "Free refill available after {minutes} minutes of play." },
                    { "heart_status_reward_ready", "Refill 5 hearts after watching an ad." },
                    { "heart_status_loading_ad", "Loading ad..." },
                    { "heart_status_editor", "Instant refill in Editor." },
                    { "heart_status_opening_ad", "Opening ad..." },
                    { "heart_status_prepare_retry", "Ad is preparing. Please try again shortly." },
                    { "heart_status_load_failed", "Failed to load ad. Please try again shortly." },
                    { "heart_status_no_reward", "No reward received. Please try again." },
                    { "heart_status_show_failed", "Failed to show ad. Please try again." },
                    { "final_credits_intro_title", "ZERO STEP COMPLETE" },
                    { "final_credits_finale_title", "STAGE 1000 COMPLETE" },
                    { "final_credits_finale_subtitle", "THE FINAL STEP IS LIT" },
                    { "final_credits_complete_title", "One Thousand Lights" },
                    { "final_credits_complete_value", "Thank you for reaching the end." },
                    { "final_credits_first_played", "The First Light" },
                    { "final_credits_stage1000_clear", "The Thousandth Step" },
                    { "final_credits_total_play_time", "Time In The Grid" },
                    { "final_credits_total_play_days", "Days Returned" },
                    { "final_credits_days_to_1000", "Journey Length" },
                    { "final_credits_fastest_stage", "Fastest Solve" },
                    { "final_credits_longest_stage", "Longest Thought" },
                    { "final_credits_first_try", "First-Try Clears" },
                    { "final_credits_no_hint", "No-Hint Clears" },
                    { "final_credits_best_streak", "Best Clear Streak" },
                    { "final_credits_best_no_reset", "Best No-Reset Streak" },
                    { "final_credits_most_retried", "Most Replayed Stage" },
                    { "final_credits_total_restarts", "Restarts Chosen" },
                    { "final_credits_total_gameovers", "Game Overs Survived" },
                    { "final_credits_heart_depleted", "Moments All Hearts Went Dark" },
                    { "final_credits_player_title", "Your Title" },
                    { "final_credits_unknown", "Unknown" },
                    { "final_credits_days_value", "{count} day(s)" },
                    { "final_credits_duration_hours", "{hours}h {minutes}m" },
                    { "final_credits_duration_minutes", "{minutes}m" },
                    { "final_credits_stage_seconds", "Stage {stage} · {time}" },
                    { "final_credits_stage_count", "Stage {stage} · {count} time(s)" },
                    { "final_credits_title_neon_master", "NEON MASTER" },
                    { "final_credits_title_intuition", "Intuition Solver" },
                    { "final_credits_title_sprinter", "Neon Sprinter" },
                    { "final_credits_title_indomitable", "Indomitable Player" },
                    { "final_credits_title_calm_solver", "Calm Solver" },
                    { "final_credits_skip", "SKIP" },
                    { "final_credits_main", "New Start" },
                    { "final_credits_replay", "Replay Credits" },
                    { "final_credits_update_button", "Update Coming" },
                    { "final_credits_update_title", "New Content Is Coming" },
                    { "final_credits_update_message", "Infinite mode, daily challenges, and weekly stages are being prepared for a future update." },
                    { "snackbar_default_new_tile_unlock", "A new tile type unlocks soon! {remainingStages} stage(s) left." },
                    { "banner_loading", "AD LOADING..." },
                    { "banner_loading_test", "TEST AD LOADING..." },
                    { "banner_default", "BANNER" },
                    { "banner_load_failed", "AD LOAD FAILED" },
                    // 특수 타일 길게 누르기 설명(TileTips). 타일 이름은 tutorial_*_title을 쓰고, 규칙은 Assets/rules/TILE_RULES.md와 맞춘다.
                    { "tile_tip_hidden_name", "Hidden Tile" },
                    { "tile_tip_short_circuit", "You can only leave toward the arrow. You can't enter this tile from the cell the arrow points to." },
                    { "tile_tip_cross_blast", "Leaving this tile takes 1 from each neighbor up, down, left and right. The tile you move into is not hit." },
                    { "tile_tip_fixed_knot", "You can first enter it only on its set move, and missing that move means failure. After you step on it, it works like a normal tile." },
                    { "tile_tip_twin_link", "Leaving this tile also takes 1 from its buddy tiles with the same letter. The tile you move into and the one you just came from in this drag are skipped." },
                    { "tile_tip_igniter", "Stepping on it reveals the linked hidden tiles so you can walk on them." },
                    { "tile_tip_hidden", "This tile appeared when a switch-on tile was stepped on. Now it works like a normal tile." },
                    { "tile_tip_blind_curtain", "Its number is covered by ?, but it still drops by 1 each time you leave it, like a normal tile." },
                    { "tile_tip_blackout", "Stepping on it turns every number into ? for the rest of this try. Memorize the board first." },
                    { "tile_tip_charge", "Leaving it takes 1 from this tile and adds 1 to each neighbor up, down, left and right. The tile you move into, tiles at 0, Order, Switch-On and Hidden tiles and the Portal don't change." },
                    { "tile_tip_portal", "You can enter it only as your very last move, after every other tile is cleared. Entering it opens the phase 2 board." },
                    { "language_system", "System" }
                }
            },
            {
                "ko",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "stage_title", "STAGE" },
                    { "settings_title", "설정" },
                    { "section_game_settings", "게임 설정" },
                    { "section_help_language", "도움말 · 언어" },
                    { "section_recommend_service", "추천 · 서비스" },
                    { "section_data_policy", "데이터 · 정책" },
                    { "label_sound", "소리" },
                    { "label_vibration", "진동" },
                    { "label_effect_level", "효과" },
                    { "effect_level_full", "전체" },
                    { "effect_level_reduced", "줄임" },
                    { "effect_level_minimal", "최소" },
                    { "menu_help", "도움말" },
                    { "menu_language", "언어 변경: {language}" },
                    { "language_select_title", "언어 선택" },
                    { "button_rate", "평가하기" },
                    { "button_remove_ads", "광고 제거" },
                    { "button_email", "개발자에게 이메일 보내기" },
                    { "button_email_short", "문의하기" },
                    { "button_reset_data", "데이터 초기화" },
                    { "button_privacy_policy", "개인정보처리방침" },
                    { "button_terms", "이용약관" },
                    { "reset_confirm_title", "경고" },
                    { "reset_confirm_message", "데이터들이 다 초기화됩니다. 정말 초기화하시겠습니까?" },
                    { "button_cancel", "취소" },
                    { "button_reset", "초기화" },
                    { "help_generic_title", "도움말" },
                    { "help_generic_description", "타일을 연결해 카운트를 0으로 만드세요." },
                    { "help_close_button", "알겠어요!" },
                    { "tutorial_badge_guide", "도움말" },
                    { "tutorial_badge_basic", "기본 가이드" },
                    { "tutorial_badge_new_tile", "새 타일 등장" },
                    { "tutorial_badge_stage_fmt", "STAGE {n}" },
                    { "tutorial_badge_safe", "제외" },
                    { "tutorial_badge_now", "지금!" },
                    { "tutorial_badge_memorize", "기억!" },
                    { "tutorial_badge_open", "열림!" },
                    { "tutorial_basic_summary", "타일을 이어 모든 숫자를 0으로!" },
                    { "tutorial_basic_live_0", "옆 칸으로 드래그" },
                    { "tutorial_basic_live_1", "지나온 칸 숫자 -1" },
                    { "tutorial_basic_live_2", "계속 이어서 이동" },
                    { "tutorial_basic_live_3", "모두 0이면 클리어!" },
                    { "tutorial_short_circuit_live_0", "화살표 방향으로만 나가기" },
                    { "tutorial_short_circuit_live_1", "화살표 쪽(→)으로 이동!" },
                    { "tutorial_short_circuit_live_2", "화살표 앞쪽은 진입 불가!" },
                    { "tutorial_short_circuit_live_3", "다른 쪽으로 돌아서 입장" },
                    { "tutorial_cross_blast_live_0", "폭발 타일에서 나가면…" },
                    { "tutorial_cross_blast_live_1", "상하좌우 십자 폭발!" },
                    { "tutorial_cross_blast_live_2", "이웃 칸 한꺼번에 -1" },
                    { "tutorial_cross_blast_live_3", "들어간 칸(2)은 제외!" },
                    { "tutorial_fixed_knot_live_0", "자물쇠 = 밟을 차례(3)" },
                    { "tutorial_fixed_knot_live_1", "이동할 때마다 숫자 -1" },
                    { "tutorial_fixed_knot_live_2", "1일 때 바로 밟기!" },
                    { "tutorial_fixed_knot_live_3", "해제! 놓치면 바로 실패" },
                    { "tutorial_twin_link_live_0", "같은 색·글자(A)는 한 팀" },
                    { "tutorial_twin_link_live_1", "한 칸에서 나가면 신호!" },
                    { "tutorial_twin_link_live_2", "짝꿍 칸도 함께 -1!" },
                    { "tutorial_twin_link_live_3", "둘 다 1이면 함께 클리어!" },
                    { "tutorial_igniter_live_0", "처음엔 안 보이는 숨은 칸" },
                    { "tutorial_igniter_live_1", "번개 타일을 밟으면 ON!" },
                    { "tutorial_igniter_live_2", "숨은 타일이 짠! 등장" },
                    { "tutorial_igniter_live_3", "새로 열린 길로 이동" },
                    { "tutorial_blind_curtain_live_0", "? 뒤에 숫자가 숨어 있어요" },
                    { "tutorial_blind_curtain_live_1", "일반 칸처럼 그대로 밟기" },
                    { "tutorial_blind_curtain_live_2", "나갈 때마다 숨은 숫자 -1" },
                    { "tutorial_blind_curtain_live_3", "0이 되면 깔끔히 사라져요" },
                    { "tutorial_blackout_live_0", "밟기 전에 숫자 기억!" },
                    { "tutorial_blackout_live_1", "달 타일을 밟으면 소등!" },
                    { "tutorial_blackout_live_2", "모든 숫자가 ?로 변경" },
                    { "tutorial_blackout_live_3", "기억으로 남은 길 이어가기" },
                    { "tutorial_charge_live_0", "+ 충전 타일로 들어가요" },
                    { "tutorial_charge_live_1", "충전 타일에서 나가면…" },
                    { "tutorial_charge_live_2", "이웃 +1! (들어간·0칸 제외)" },
                    { "tutorial_charge_live_3", "늘어난 칸을 다시 지워요" },
                    { "tutorial_portal_live_0", "다른 칸이 남으면 잠김" },
                    { "tutorial_portal_live_1", "다 지우면 포탈 열림!" },
                    { "tutorial_portal_live_2", "마지막으로 포탈 입장!" },
                    { "tutorial_portal_live_3", "2페이즈까지 풀면 클리어!" },
                    { "tutorial_basic_title", "기본 플레이 방법" },
                    { "tutorial_basic_description", "" },
                    { "tutorial_basic_instructions", "1. 옆 칸으로 드래그해서 이동\n2. 칸에서 나갈 때 숫자 -1\n3. 모든 숫자가 0이면 클리어" },
                    { "tutorial_short_circuit_title", "한방향 타일" },
                    { "tutorial_short_circuit_description", "화살표 방향으로만 나가요." },
                    { "tutorial_short_circuit_instructions", "1. 화살표 방향으로만 나가기\n2. 화살표 앞쪽에서는 진입 불가" },
                    { "tutorial_short_circuit_hint_intro", "한방향 타일은 화살표가 가리키는 쪽으로만 나갈 수 있습니다." },
                    { "tutorial_short_circuit_step_exit", "타일을 밟은 뒤에는 화살표 방향으로 나가세요." },
                    { "tutorial_short_circuit_step_blocked_entry", "화살표 방향 쪽에서는 이 타일로 들어올 수 없습니다." },
                    { "tutorial_short_circuit_step_follow", "타일을 벗어난 뒤에는 다음 타일에서 경로를 이어갈 수 있습니다." },
                    { "tutorial_short_circuit_step_remember", "기억하세요. 나갈 땐 화살표 쪽, 들어올 땐 그쪽이 막혀 있습니다." },
                    { "tutorial_cross_blast_title", "십자폭발 타일" },
                    { "tutorial_cross_blast_description", "나갈 때 상하좌우 이웃 -1." },
                    { "tutorial_cross_blast_instructions", "1. 나갈 때 상하좌우 이웃 -1\n2. 방금 들어간 칸은 제외" },
                    { "tutorial_cross_blast_step_intro", "십자폭발 타일은 주변 네 방향에 영향을 줍니다." },
                    { "tutorial_cross_blast_step_blast", "타일을 밟고 나가면 십자 폭발이 켜집니다." },
                    { "tutorial_cross_blast_step_adjacent", "주변 타일들의 카운트가 1씩 줄어듭니다." },
                    { "tutorial_cross_blast_step_exclude", "내가 이동한 다음 타일은 폭발에서 제외됩니다." },
                    { "tutorial_fixed_knot_title", "순서 타일" },
                    { "tutorial_fixed_knot_description", "자물쇠가 1일 때 꼭 밟기." },
                    { "tutorial_fixed_knot_instructions", "1. 자물쇠가 1일 때 꼭 밟기\n2. 차례를 놓치면 바로 실패" },
                    { "tutorial_fixed_knot_step_intro", "숫자는 꼭 밟아야 하는 순서를 뜻합니다." },
                    { "tutorial_fixed_knot_step_countdown", "이동할수록 필요한 순서가 가까워집니다." },
                    { "tutorial_fixed_knot_step_exact", "1이 되었을 때 정확히 밟아야 합니다." },
                    { "tutorial_fixed_knot_step_missed", "순서가 지나가면 스테이지가 실패합니다." },
                    { "tutorial_twin_link_title", "짝꿍 타일" },
                    { "tutorial_twin_link_description", "같은 색·글자 타일은 함께 감소." },
                    { "tutorial_twin_link_instructions", "1. 같은 색·글자 타일은 한 팀\n2. 하나에서 나가면 짝꿍도 -1" },
                    { "tutorial_twin_link_step_intro", "같은 색 짝꿍 타일은 서로 연결되어 있습니다." },
                    { "tutorial_twin_link_step_leave", "짝꿍 타일 하나에서 이동해보세요." },
                    { "tutorial_twin_link_step_pair", "연결된 짝꿍도 함께 카운트가 줄어듭니다." },
                    { "tutorial_twin_link_step_together", "짝꿍들이 너무 먼저 사라지지 않게 같이 정리하세요." },
                    { "tutorial_igniter_title", "켜기 타일" },
                    { "tutorial_igniter_description", "밟으면 숨은 타일이 켜져요." },
                    { "tutorial_igniter_instructions", "1. 밟으면 숨은 타일이 켜져요\n2. 열린 타일로 길 이어가기" },
                    { "tutorial_igniter_step_intro", "숨은 타일들은 처음엔 보이지 않습니다." },
                    { "tutorial_igniter_step_trigger", "켜기 타일을 밟아보세요." },
                    { "tutorial_igniter_step_reveal", "숨은 타일들이 켜지고 밟을 수 있게 됩니다." },
                    { "tutorial_igniter_step_continue", "새로 열린 길을 이어가세요." },
                    { "tutorial_blind_curtain_title", "가림 타일" },
                    { "tutorial_blind_curtain_description", "숫자만 ?로 가려진 일반 칸." },
                    { "tutorial_blind_curtain_instructions", "1. 숫자만 ?로 가려진 일반 칸\n2. 나갈 때마다 숨은 숫자 -1" },
                    { "tutorial_blind_curtain_step_intro", "카운트가 물음표로 가려져 있습니다." },
                    { "tutorial_blind_curtain_step_unknown", "숫자는 안 보여도 밟아서 줄일 수 있습니다." },
                    { "tutorial_blind_curtain_step_normal", "사라질 때까지 일반 타일처럼 이어가면 됩니다." },
                    { "tutorial_blackout_title", "깜깜 타일" },
                    { "tutorial_blackout_description", "밟으면 모든 숫자가 ?로 변해요." },
                    { "tutorial_blackout_instructions", "1. 밟으면 모든 숫자가 ?로 변해요\n2. 밟기 전에 숫자 미리 기억!" },
                    { "tutorial_blackout_step_intro", "깜깜 타일은 자기 숫자도 숨깁니다." },
                    { "tutorial_blackout_step_trigger", "밟으면 깜깜 효과가 시작됩니다." },
                    { "tutorial_blackout_step_flip", "모든 타일 숫자가 물음표로 바뀝니다." },
                    { "tutorial_blackout_step_memory", "기억한 숫자로 남은 경로를 이어가세요." },
                    { "snackbar_short_circuit_only_direction", "{direction}으로만 이동할 수 있습니다." },
                    { "snackbar_short_circuit_blocked_entry", "{direction} 방향에서는 진입할 수 없습니다." },
                    { "snackbar_fixed_knot_only_order", "순서 타일은 숫자가 1일 때만 밟을 수 있어요. (지금 {order})" },
                    { "snackbar_fixed_knot_missed", "순서 타일은 정해진 순서에 꼭 밟아야 합니다." },
                    { "snackbar_gameover_no_legal_move", "더 이동할 수 없어 게임오버입니다." },
                    { "snackbar_gameover_unreachable_remaining_tiles", "남은 타일로 다시 이어갈 수 없어 게임오버입니다." },
                    { "snackbar_gameover_hidden_untriggerable", "남은 숨은 타일을 켤 수 없어 게임오버입니다." },
                    { "snackbar_gameover_short_circuit_blocked", "한방향 타일 규칙 때문에 길이 막혔습니다." },
                    { "snackbar_gameover_invalid_current_start", "현재 위치에서 이어갈 수 없어 게임오버입니다." },
                    { "snackbar_hint_no_path", "지금 위치에서는 보여줄 힌트 경로가 없습니다." },
                    { "snackbar_hint_no_solution_restart", "클리어할 수 있는 힌트가 없습니다. 재시작하세요." },
                    { "snackbar_hint_solver_timeout", "힌트 계산이 오래 걸립니다. 몇 칸 더 진행한 뒤 다시 눌러주세요." },
                    { "snackbar_hint_lift_at_end", "힌트 끝에서 손을 한 번 뗀 뒤 이어서 가세요." },
                    { "hint_loading", "클리어 힌트를 찾는 중..." },
                    { "snackbar_idle_hint_bonus_granted", "무료 힌트가 지급되었습니다." },
                    { "snackbar_back_again_to_exit", "한 번 더 누르면 종료돼요" },
                    { "snackbar_hint_recharging", "힌트 충전 중입니다: {time}" },
                    { "snackbar_skip_recharging", "스킵 충전 중입니다: {time}" },
                    { "clear_card_title", "클리어!" },
                    { "clear_card_one_stroke", "한붓 보너스!" },
                    { "clear_card_best", "최고 기록!" },
                    { "clear_card_tap", "탭해서 계속" },
                    { "help_free_hint", "막혔나요? 제로가 힌트를 하나 줄게요!" },
                    { "help_free_skip", "이번 판은 스킵이 무료예요" },
                    { "help_almost", "거의 다 왔어요! {n}칸 남았어요" },
                    { "portal_phase_chip", "2페이즈!" },
                    { "snackbar_portal_last", "포탈은 마지막 칸이에요. 다른 칸을 먼저 모두 지워요." },
                    { "tutorial_portal_title", "포탈" },
                    { "tutorial_portal_description", "마지막에 입장하면 2페이즈 등장." },
                    { "tutorial_portal_instructions", "1. 다른 칸을 다 지우고 마지막에 입장\n2. 새 판(2페이즈)까지 풀면 클리어\n3. 2페이즈 실패 시 1페이즈부터 다시" },
                    { "tutorial_portal_step_intro", "이것이 포탈이에요." },
                    { "tutorial_portal_step_clear", "다른 칸을 먼저 지워요." },
                    { "tutorial_portal_step_enter", "마지막으로 포탈에 들어가요." },
                    { "tutorial_portal_step_phase2", "2페이즈가 나와요. 이것까지 풀면 클리어!" },
                    { "lab_title", "LAB" },
                    { "lab_variant_normal", "기본 판" },
                    { "lab_variant_one_stroke", "한붓 · 손을 떼면 실패" },
                    { "lab_variant_heavy", "무거운 판 · 큰 숫자" },
                    { "lab_variant_memory", "기억 · 숫자가 곧 가려져요" },
                    { "lab_clear", "LAB {n} 클리어!" },
                    { "lab_retry_lifted", "손을 떼면 안 돼요!" },
                    { "home_title", "무한 연구소" },
                    { "home_subtitle", "1000판을 모두 깼어요.\n끝없이 이어지는 판에 도전해 보세요." },
                    { "home_subtitle_new", "무한 연구소가 열렸어요!\n끝없이 이어지는 판에 도전해 보세요." },
                    { "home_lab_button", "무한 연구소 도전하기" },
                    { "home_stage_button", "스테이지 다시 하기" },
                    { "map_back_to_stage", "{n}판으로 돌아가기" },
                    { "map_chapter", "챕터 {n}" },
                    { "map_complete", "완성!" },
                    { "map_continue", "이어하기" },
                    { "map_latest", "최신 판" },
                    { "map_lab", "무한 연구소" },
                    { "map_locked_hint", "앞 판을 먼저 깨야 열려요" },
                    { "switch_on", "켜짐" },
                    { "switch_off", "꺼짐" },
                    { "splash_loading", "불러오는 중" },
                    { "challenge_label", "도전" },
                    { "challenge_done", "도전 성공!" },
                    { "challenge_one_stroke", "한 획으로 끝내기" },
                    { "challenge_end_marked", "별 칸에서 끝내기" },
                    { "challenge_flawless", "실패·되돌리기 없이" },
                    { "fever_title", "FEVER" },
                    { "fever_banner", "FEVER TIME!" },
                    { "fever_result_title", "피버 끝!" },
                    { "fever_result_sub", "{pops}칸 터뜨림 · 힌트 +{hints}" },
                    { "fever_skip_blocked", "피버 중에는 스킵할 수 없어요." },
                    { "fail_badge_fixed_knot", "순서 놓침!" },
                    { "fail_badge_unreachable", "고립됨!" },
                    { "fail_badge_hidden", "열 수 없음!" },
                    { "fail_badge_short_circuit", "방향 막힘!" },
                    { "fail_badge_lifted", "손을 뗌!" },
                    { "fail_badge_blocked", "길이 막힘!" },
                    { "boss_stage_title_fmt", "BOSS" },
                    { "boss_stage_announce", "챕터 {n} 보스 스테이지!" },
                    { "boss_chapter_clear_title", "챕터 {n} 완성!" },
                    { "boss_reward_hint", "보상 · 힌트 +1 획득!" },
                    { "lab_unlocked_chip", "무한 연구소 해금! 지도에서 도전해 보세요" },
                    { "map_lab_locked_fmt", "연구소 · {n}판" },
                    { "daily_badge", "DAILY PUZZLE" },
                    { "daily_title", "오늘의 퍼즐" },
                    { "daily_hud_title", "DAILY" },
                    { "daily_streak_fmt", "{n}일 연속 도장" },
                    { "daily_best_fmt", "최고 {n}일" },
                    { "daily_milestone_fmt", "{d}일 연속 시 힌트 +{h} ({r}일 남음)" },
                    { "daily_today_section", "오늘의 3단계 도전" },
                    { "daily_date_section_fmt", "{m}월 {d}일 퍼즐" },
                    { "daily_tier_easy", "가벼운 판" },
                    { "daily_tier_medium", "보통 판" },
                    { "daily_tier_hard", "도전 판" },
                    { "daily_tier_easy_sub", "특수 1개" },
                    { "daily_tier_medium_sub", "특수 2개" },
                    { "daily_tier_hard_sub", "특수 3개" },
                    { "daily_cleared", "완료 ✓" },
                    { "daily_replay", "다시 하기" },
                    { "daily_play", "도전하기" },
                    { "daily_month_fmt", "{y}년 {m}월" },
                    { "daily_month_stamps_fmt", "이번 달 도장 {n} / {t}" },
                    { "daily_weekdays", "일,월,화,수,목,금,토" },
                    { "daily_clear_title", "데일리 클리어!" },
                    { "daily_stamp_earned", "오늘 달력에 도장이 찍혔어요!" },
                    { "daily_stamp_badge", "오늘 도장 획득!" },
                    { "daily_streak_reward_fmt", "{d}일 연속 달성! 힌트 +{h}" },
                    { "collection_badge", "COLLECTION" },
                    { "collection_title", "도감 & 트로피" },
                    { "collection_tab_trophies", "기록 · 트로피" },
                    { "collection_tab_tiles", "타일 도감" },
                    { "stat_total_stars", "모은 별" },
                    { "stat_highest_stage", "최고 스테이지" },
                    { "stat_best_streak", "최장 연승" },
                    { "stat_boss_fmt", "보스 {n}/50" },
                    { "stat_daily_play", "데일리 · 플레이" },
                    { "stat_daily_fmt", "도장 {n}일" },
                    { "collection_achievements_header", "업적 트로피" },
                    { "compendium_hint", "발견한 타일을 누르면 애니메이션 도움말이 열려요" },
                    { "compendium_locked_fmt", "{n}판에서 등장" },
                    { "ach_clear_stage_10", "10스테이지 클리어" },
                    { "ach_clear_stage_100", "100스테이지 클리어" },
                    { "ach_clear_stage_500", "500스테이지 클리어" },
                    { "ach_clear_stage_1000", "1000스테이지 완전 정복" },
                    { "ach_no_hint_clear_10", "노힌트 클리어 10회" },
                    { "ach_no_hint_clear_100", "노힌트 클리어 100회" },
                    { "ach_first_try_clear_10", "첫 시도 클리어 10회" },
                    { "ach_first_try_clear_100", "첫 시도 클리어 100회" },
                    { "ach_clear_streak_10", "10연승 달성" },
                    { "ach_clear_streak_50", "50연승 달성" },
                    { "ach_no_reset_clear_streak_10", "노리셋 10연승" },
                    { "ach_no_reset_clear_streak_50", "노리셋 50연승" },
                    { "ach_total_play_time_1h", "누적 플레이 1시간" },
                    { "ach_total_play_time_10h", "누적 플레이 10시간" },
                    { "ach_total_retries_50", "다시 도전 50회" },
                    { "ach_total_gameovers_50", "게임오버 50회" },
                    { "ach_heart_depleted_1", "첫 하트 소진 경험" },
                    { "snackbar_stage_stars", "클리어!  {stars}" },
                    { "snackbar_stage_stars_one_stroke", "클리어!  {stars}   한붓 보너스!" },
                    { "tutorial_charge_title", "충전 타일" },
                    { "tutorial_charge_description", "나갈 때 상하좌우 이웃 +1." },
                    { "tutorial_charge_instructions", "1. 나갈 때 상하좌우 이웃 +1\n2. 방금 들어간 칸·0칸은 제외" },
                    { "tutorial_charge_step_intro", "이것이 충전 타일이에요." },
                    { "tutorial_charge_step_enter", "충전 타일로 들어가세요." },
                    { "tutorial_charge_step_charge", "나가는 순간 이웃이 +1 됐어요." },
                    { "tutorial_charge_step_return", "늘어난 칸은 다시 와서 지나가야 해요." },
                    { "snackbar_undo_unavailable", "지금은 되돌릴 이동이 없어요." },
                    { "snackbar_heart_first_loss", "하트는 막혀서 실패할 때만 줄어요. 리셋과 되돌리기는 무료예요." },
                    { "heart_wait_button_waiting", "{time} 후 무료 충전" },
                    { "heart_wait_button_ready", "무료로 하트 5개 받기" },
                    { "heart_status_offline", "인터넷 연결이 없어요. 잠시 기다리면 무료로 충전돼요." },
                    { "heart_status_load_failed_retrying", "광고를 불러오지 못했어요. 자동으로 다시 시도하는 중..." },
                    { "snackbar_skip_final_stage", "마지막 스테이지는 건너뛸 수 없어요." },
                    { "snackbar_skip_confirm", "한 번 더 누르면 이 스테이지를 건너뜁니다." },
                    { "snackbar_assist_ad_unavailable", "광고가 아직 준비되지 않았어요. 무료 충전까지 {time}" },
                    { "snackbar_assist_ad_offline", "인터넷 연결이 없어요. 무료 충전까지 {time}" },
                    { "direction_left", "왼쪽" },
                    { "direction_right", "오른쪽" },
                    { "direction_up", "위쪽" },
                    { "direction_down", "아래쪽" },
                    { "tutorial_hint_connect", "왼쪽 타일에서 시작해 경로를 연결해보세요." },
                    { "tutorial_step_start", "왼쪽에서 시작" },
                    { "tutorial_step_left", "왼쪽 타일 카운트 -1" },
                    { "tutorial_step_center", "중앙 타일 카운트 -1" },
                    { "tutorial_step_right", "오른쪽 타일 카운트 -1" },
                    { "tutorial_step_clear", "남은 카운트 0: 스테이지 클리어!" },
                    { "heart_rewarded_title", "하트가 모두 소진됐어요" },
                    { "heart_rewarded_message", "광고를 보면 바로, 잠시 기다리면 무료로 하트 5개가 충전됩니다." },
                    { "heart_rewarded_hint", "보상: 하트 5개 + 즉시 재시작" },
                    { "heart_rewarded_button", "광고 보고 하트 5개 충전" },
                    { "heart_session_title", "무료 하트 충전 기회" },
                    { "heart_session_message", "{minutes}분 이상 플레이했기 때문에 하트 5개를 무료로 충전해드립니다." },
                    { "heart_session_hint", "보상: 하트 5개 + 즉시 재시작 (광고 없음)" },
                    { "heart_session_button", "무료 충전 확인" },
                    { "heart_status_session_reward", "{minutes}분 플레이 보상으로 무료 충전 가능합니다." },
                    { "heart_status_reward_ready", "광고 시청 후 하트 5개 충전" },
                    { "heart_status_loading_ad", "광고를 불러오는 중입니다..." },
                    { "heart_status_editor", "에디터에서는 즉시 충전됩니다." },
                    { "heart_status_opening_ad", "광고를 여는 중입니다..." },
                    { "heart_status_prepare_retry", "광고를 준비 중입니다. 잠시 후 다시 시도해 주세요." },
                    { "heart_status_load_failed", "광고 준비에 실패했습니다. 잠시 후 다시 시도해 주세요." },
                    { "heart_status_no_reward", "보상을 받지 못했습니다. 다시 시도해 주세요." },
                    { "heart_status_show_failed", "광고 표시 실패. 다시 시도해 주세요." },
                    { "final_credits_intro_title", "ZERO STEP COMPLETE" },
                    { "final_credits_finale_title", "STAGE 1000 COMPLETE" },
                    { "final_credits_finale_subtitle", "마지막 스텝이 켜졌습니다" },
                    { "final_credits_complete_title", "천 개의 불빛" },
                    { "final_credits_complete_value", "마지막 스텝까지 함께해줘서 고마워요." },
                    { "final_credits_first_played", "처음 불이 켜진 날" },
                    { "final_credits_stage1000_clear", "천 번째 스텝을 넘은 날" },
                    { "final_credits_total_play_time", "네온 격자 안에서 보낸 시간" },
                    { "final_credits_total_play_days", "다시 돌아온 날들" },
                    { "final_credits_days_to_1000", "1000까지 걸린 여정" },
                    { "final_credits_fastest_stage", "가장 빠른 해결" },
                    { "final_credits_longest_stage", "가장 오래 머문 생각" },
                    { "final_credits_first_try", "첫 시도 클리어" },
                    { "final_credits_no_hint", "힌트 없이 클리어" },
                    { "final_credits_best_streak", "최고 연속 클리어" },
                    { "final_credits_best_no_reset", "리셋 없이 이어간 최고 기록" },
                    { "final_credits_most_retried", "가장 많이 다시 도전한 스테이지" },
                    { "final_credits_total_restarts", "다시 시작한 횟수" },
                    { "final_credits_total_gameovers", "넘어졌다가 다시 선 횟수" },
                    { "final_credits_heart_depleted", "모든 하트가 꺼진 순간" },
                    { "final_credits_player_title", "당신의 칭호" },
                    { "final_credits_unknown", "기록 없음" },
                    { "final_credits_days_value", "{count}일" },
                    { "final_credits_duration_hours", "{hours}시간 {minutes}분" },
                    { "final_credits_duration_minutes", "{minutes}분" },
                    { "final_credits_stage_seconds", "{stage}스테이지 · {time}" },
                    { "final_credits_stage_count", "{stage}스테이지 · {count}회" },
                    { "final_credits_title_neon_master", "NEON MASTER" },
                    { "final_credits_title_intuition", "직감의 해결사" },
                    { "final_credits_title_sprinter", "네온 스프린터" },
                    { "final_credits_title_indomitable", "불굴의 플레이어" },
                    { "final_credits_title_calm_solver", "침착한 해결사" },
                    { "final_credits_skip", "스킵" },
                    { "final_credits_main", "새로시작" },
                    { "final_credits_replay", "크레딧 다시 보기" },
                    { "final_credits_update_button", "업데이트 예정" },
                    { "final_credits_update_title", "새로운 콘텐츠를 준비 중입니다" },
                    { "final_credits_update_message", "무한 모드, 데일리 챌린지, 위클리 스테이지를 이후 업데이트로 준비하고 있습니다." },
                    { "snackbar_default_new_tile_unlock", "새로운 타입의 타일이 열립니다! {remainingStages}스테이지 남았습니다." },
                    { "banner_loading", "광고 로딩 중..." },
                    { "banner_loading_test", "테스트 광고 로딩 중..." },
                    { "banner_default", "배너" },
                    { "banner_load_failed", "광고 로드 실패" },
                    // 특수 타일 길게 누르기 설명(TileTips). 타일 이름은 tutorial_*_title을 쓰고, 규칙은 Assets/rules/TILE_RULES.md와 맞춘다.
                    { "tile_tip_hidden_name", "숨은 타일" },
                    { "tile_tip_short_circuit", "화살표 쪽으로만 나갈 수 있어요. 화살표가 가리키는 칸에서는 이 타일로 들어올 수 없어요." },
                    { "tile_tip_cross_blast", "이 타일을 떠나면 상하좌우 이웃 칸이 1씩 줄어요. 다음에 들어가는 칸은 줄지 않아요." },
                    { "tile_tip_fixed_knot", "정해진 순서의 이동에서만 처음 들어갈 수 있고, 그 순서를 놓치면 실패해요. 한 번 밟은 뒤에는 일반 타일이 돼요." },
                    { "tile_tip_twin_link", "이 타일을 떠나면 같은 글자의 짝꿍 타일도 1씩 줄어요. 들어가는 칸과 이번 드래그에서 바로 전에 지나온 칸은 줄지 않아요." },
                    { "tile_tip_igniter", "밟는 순간 연결된 숨은 타일들이 나타나 밟을 수 있게 돼요." },
                    { "tile_tip_hidden", "켜기 타일을 밟아서 나타난 칸이에요. 이제 일반 타일처럼 밟으면 돼요." },
                    { "tile_tip_blind_curtain", "숫자가 ?로 가려져 있을 뿐, 일반 타일처럼 떠날 때마다 1씩 줄어요." },
                    { "tile_tip_blackout", "밟는 순간 이번 시도 동안 모든 숫자가 ?로 바뀌어요. 밟기 전에 판을 기억해 두세요." },
                    { "tile_tip_charge", "떠날 때 이 타일은 1 줄고, 상하좌우 이웃 칸은 1씩 늘어요. 들어가는 칸, 0인 칸, 순서·켜기·숨은 타일과 포탈은 늘지 않아요." },
                    { "tile_tip_portal", "다른 칸을 모두 지운 뒤 마지막 이동으로만 들어갈 수 있어요. 들어가면 2페이즈 판이 나와요." },
                    { "language_system", "시스템" }
                }
            },
            {
                "ja",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "設定" },
                    { "menu_language", "言語: {language}" },
                    { "button_rate", "評価する" },
                    { "button_remove_ads", "広告を削除" },
                    { "button_email", "開発者にメール" },
                    { "button_reset_data", "データ初期化" },
                    { "button_privacy_policy", "プライバシーポリシー" },
                    { "button_terms", "利用規約" },
                    { "button_cancel", "キャンセル" },
                    { "button_reset", "初期化" },
                    { "heart_rewarded_title", "ハートがなくなりました" },
                    { "snackbar_default_new_tile_unlock", "新しいタイルがもうすぐ解放! 残り{remainingStages}ステージ" },
                    { "language_system", "システム" }
                }
            },
            {
                "zh-Hans",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "设置" },
                    { "menu_language", "语言: {language}" },
                    { "button_rate", "去评分" },
                    { "button_remove_ads", "移除广告" },
                    { "button_email", "联系开发者" },
                    { "button_reset_data", "重置数据" },
                    { "button_privacy_policy", "隐私政策" },
                    { "button_terms", "服务条款" },
                    { "button_cancel", "取消" },
                    { "button_reset", "重置" },
                    { "heart_rewarded_title", "体力已耗尽" },
                    { "snackbar_default_new_tile_unlock", "新类型方块即将解锁！还剩{remainingStages}关" },
                    { "language_system", "系统" }
                }
            },
            {
                "zh-Hant",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "設定" },
                    { "menu_language", "語言: {language}" },
                    { "button_rate", "評分" },
                    { "button_remove_ads", "移除廣告" },
                    { "button_email", "聯絡開發者" },
                    { "button_reset_data", "重設資料" },
                    { "button_privacy_policy", "隱私權政策" },
                    { "button_terms", "服務條款" },
                    { "button_cancel", "取消" },
                    { "button_reset", "重設" },
                    { "heart_rewarded_title", "愛心已用完" },
                    { "snackbar_default_new_tile_unlock", "新類型方塊即將解鎖！剩下{remainingStages}關" },
                    { "language_system", "系統" }
                }
            },
            {
                "es",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "Configuración" },
                    { "menu_language", "Idioma: {language}" },
                    { "button_rate", "Califícanos" },
                    { "button_remove_ads", "Quitar anuncios" },
                    { "button_email", "Contactar al desarrollador" },
                    { "button_reset_data", "Restablecer datos" },
                    { "button_privacy_policy", "Política de privacidad" },
                    { "button_terms", "Términos de servicio" },
                    { "button_cancel", "Cancelar" },
                    { "button_reset", "Restablecer" },
                    { "heart_rewarded_title", "Sin corazones" },
                    { "snackbar_default_new_tile_unlock", "¡Nuevo tipo de ficha pronto! Quedan {remainingStages} niveles." },
                    { "language_system", "Sistema" }
                }
            },
            {
                "fr",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "Paramètres" },
                    { "menu_language", "Langue : {language}" },
                    { "button_rate", "Noter" },
                    { "button_remove_ads", "Supprimer les pubs" },
                    { "button_email", "Contacter le développeur" },
                    { "button_reset_data", "Réinitialiser les données" },
                    { "button_privacy_policy", "Politique de confidentialité" },
                    { "button_terms", "Conditions d'utilisation" },
                    { "button_cancel", "Annuler" },
                    { "button_reset", "Réinitialiser" },
                    { "heart_rewarded_title", "Plus de cœurs" },
                    { "snackbar_default_new_tile_unlock", "Nouveau type de tuile bientôt ! {remainingStages} niveau(x) restant(s)." },
                    { "language_system", "Système" }
                }
            },
            {
                "de",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "Einstellungen" },
                    { "menu_language", "Sprache: {language}" },
                    { "button_rate", "Bewerten" },
                    { "button_remove_ads", "Werbung entfernen" },
                    { "button_email", "Entwickler kontaktieren" },
                    { "button_reset_data", "Daten zurücksetzen" },
                    { "button_privacy_policy", "Datenschutz" },
                    { "button_terms", "Nutzungsbedingungen" },
                    { "button_cancel", "Abbrechen" },
                    { "button_reset", "Zurücksetzen" },
                    { "heart_rewarded_title", "Keine Herzen mehr" },
                    { "snackbar_default_new_tile_unlock", "Neuer Kacheltyp bald verfügbar! Noch {remainingStages} Stufe(n)." },
                    { "language_system", "System" }
                }
            },
            {
                "pt",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "Configurações" },
                    { "menu_language", "Idioma: {language}" },
                    { "button_rate", "Avaliar" },
                    { "button_remove_ads", "Remover anúncios" },
                    { "button_email", "Contatar desenvolvedor" },
                    { "button_reset_data", "Redefinir dados" },
                    { "button_privacy_policy", "Política de privacidade" },
                    { "button_terms", "Termos de serviço" },
                    { "button_cancel", "Cancelar" },
                    { "button_reset", "Redefinir" },
                    { "heart_rewarded_title", "Sem corações" },
                    { "snackbar_default_new_tile_unlock", "Novo tipo de peça em breve! Faltam {remainingStages} fase(s)." },
                    { "language_system", "Sistema" }
                }
            },
            {
                "ru",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "Настройки" },
                    { "menu_language", "Язык: {language}" },
                    { "button_rate", "Оценить" },
                    { "button_remove_ads", "Убрать рекламу" },
                    { "button_email", "Связаться с разработчиком" },
                    { "button_reset_data", "Сбросить данные" },
                    { "button_privacy_policy", "Политика конфиденциальности" },
                    { "button_terms", "Условия использования" },
                    { "button_cancel", "Отмена" },
                    { "button_reset", "Сброс" },
                    { "heart_rewarded_title", "Сердца закончились" },
                    { "snackbar_default_new_tile_unlock", "Скоро откроется новый тип плитки! Осталось {remainingStages} этап(ов)." },
                    { "language_system", "Система" }
                }
            },
            {
                "id",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "Pengaturan" },
                    { "menu_language", "Bahasa: {language}" },
                    { "button_rate", "Beri Nilai" },
                    { "button_remove_ads", "Hapus Iklan" },
                    { "button_email", "Hubungi Developer" },
                    { "button_reset_data", "Reset Data" },
                    { "button_privacy_policy", "Kebijakan Privasi" },
                    { "button_terms", "Syarat Layanan" },
                    { "button_cancel", "Batal" },
                    { "button_reset", "Reset" },
                    { "heart_rewarded_title", "Heart habis" },
                    { "snackbar_default_new_tile_unlock", "Tipe tile baru segera terbuka! Tersisa {remainingStages} stage." },
                    { "language_system", "Sistem" }
                }
            },
            {
                "th",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    { "settings_title", "ตั้งค่า" },
                    { "menu_language", "ภาษา: {language}" },
                    { "button_rate", "ให้คะแนน" },
                    { "button_remove_ads", "ลบโฆษณา" },
                    { "button_email", "ติดต่อผู้พัฒนา" },
                    { "button_reset_data", "รีเซ็ตข้อมูล" },
                    { "button_privacy_policy", "นโยบายความเป็นส่วนตัว" },
                    { "button_terms", "ข้อกำหนดการใช้งาน" },
                    { "button_cancel", "ยกเลิก" },
                    { "button_reset", "รีเซ็ต" },
                    { "heart_rewarded_title", "หัวใจหมดแล้ว" },
                    { "snackbar_default_new_tile_unlock", "ไทล์ชนิดใหม่กำลังจะปลดล็อก! เหลืออีก {remainingStages} ด่าน" },
                    { "language_system", "ระบบ" }
                }
            }
        };

    public static string[] GetSelectionOrder()
    {
        string[] copy = new string[SelectionOrder.Length];
        Array.Copy(SelectionOrder, copy, SelectionOrder.Length);
        return copy;
    }

    public static string NormalizeSelectionCode(string selectionCode)
    {
        if (string.IsNullOrWhiteSpace(selectionCode))
            return LanguageAuto;

        string trimmed = selectionCode.Trim();
        if (string.Equals(trimmed, LanguageAuto, StringComparison.OrdinalIgnoreCase))
            return LanguageAuto;

        string normalizedLanguage = NormalizeLanguageCode(trimmed);
        return SupportedLanguages.Contains(normalizedLanguage) ? normalizedLanguage : LanguageAuto;
    }

    public static string ResolveActiveLanguageCode(string selectionCode)
    {
        string normalizedSelection = NormalizeSelectionCode(selectionCode);
        if (string.Equals(normalizedSelection, LanguageAuto, StringComparison.OrdinalIgnoreCase))
            return ResolveSystemLanguageCode();

        return NormalizeLanguageCode(normalizedSelection);
    }

    public static string ResolveSystemLanguageCode()
    {
        return Application.systemLanguage == SystemLanguage.Korean ? "ko" : "en";
    }

    public static string GetNextSelectionCode(string currentSelectionCode)
    {
        string normalized = NormalizeSelectionCode(currentSelectionCode);
        int currentIndex = 0;
        for (int i = 0; i < SelectionOrder.Length; i++)
        {
            if (string.Equals(SelectionOrder[i], normalized, StringComparison.OrdinalIgnoreCase))
            {
                currentIndex = i;
                break;
            }
        }

        int nextIndex = (currentIndex + 1) % SelectionOrder.Length;
        return SelectionOrder[nextIndex];
    }

    public static string GetLanguageDisplayName(string selectionOrLanguageCode)
    {
        string normalizedSelection = NormalizeSelectionCode(selectionOrLanguageCode);
        if (LanguageDisplayNames.TryGetValue(normalizedSelection, out string name) && !string.IsNullOrEmpty(name))
            return name;

        string normalizedLanguage = NormalizeLanguageCode(selectionOrLanguageCode);
        if (LanguageDisplayNames.TryGetValue(normalizedLanguage, out name) && !string.IsNullOrEmpty(name))
            return name;

        return "English";
    }

    public static string Get(string key, string activeLanguageCode)
    {
        if (string.IsNullOrEmpty(key))
            return string.Empty;

        string normalizedLanguage = NormalizeLanguageCode(activeLanguageCode);

        if (TryGetByLanguageAndKey(normalizedLanguage, key, out string text))
            return text;
        if (TryGetByLanguageAndKey("en", key, out text))
            return text;

        return key;
    }

    public static string Get(string key, string activeLanguageCode, params (string key, string value)[] replacements)
    {
        string text = Get(key, activeLanguageCode);
        if (replacements == null || replacements.Length == 0)
            return text;

        for (int i = 0; i < replacements.Length; i++)
        {
            string token = "{" + replacements[i].key + "}";
            string value = replacements[i].value ?? string.Empty;
            text = text.Replace(token, value);
        }

        return text;
    }

    private static bool TryGetByLanguageAndKey(string languageCode, string key, out string value)
    {
        value = null;
        if (string.IsNullOrEmpty(languageCode))
            return false;

        if (!Translations.TryGetValue(languageCode, out Dictionary<string, string> table) || table == null)
            return false;

        return table.TryGetValue(key, out value) && !string.IsNullOrEmpty(value);
    }

    private static string NormalizeLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
            return "en";

        string code = languageCode.Trim();

        if (string.Equals(code, "zh", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "zh-cn", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "zh-sg", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "zh-hans", StringComparison.OrdinalIgnoreCase))
            return "zh-Hans";

        if (string.Equals(code, "zh-tw", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "zh-hk", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "zh-hant", StringComparison.OrdinalIgnoreCase))
            return "zh-Hant";

        if (string.Equals(code, "pt-br", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "pt-pt", StringComparison.OrdinalIgnoreCase))
            return "pt";

        string lowered = code.ToLowerInvariant();
        if (SupportedLanguages.Contains(lowered))
            return lowered;

        if (SupportedLanguages.Contains(code))
            return code;

        return "en";
    }
}
