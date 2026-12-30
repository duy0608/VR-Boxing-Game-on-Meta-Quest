using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using VRBoxing.Khoa.Storage;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VRBoxing.Khoa
{
    public sealed partial class UIManager
    {
        private const string ProfileKey = "VRBoxing.Ximi.LastPlayer.v1";
        private static readonly Color RecordBlue = new Color(.085f, .22f, .36f);
        private static readonly Color Mint = new Color(.43f, .95f, .73f);
        private enum ScreenMode { Main, Name, History, Ranks, Rounds }
        private enum AfterName { Menu, Start, History }
        private ScreenMode screen;
        private AfterName afterName;
        private bool enteredMenu, replaceName;
        private string activeName = "", draft = "", selectedId = "", selectedTitle = "";
        private GameObject namePage, listPage;
        private Text profileLabel, nameText, nameHint, submitText, saveText;
        private Text listTitle, listHint, listMessage, pageNumber, returnText;
        private Button previous, next, retrySave;
        private readonly Button[] rows = new Button[MatchDatabase.PageSize];
        private readonly Text[,] cells = new Text[MatchDatabase.PageSize + 1, 6];
        private List<string[]> resultRows;
        private int pageIndex, historyIndex;
        private MatchDatabase Database => gameManager.Records.Database;
#if ENABLE_INPUT_SYSTEM
        private Keyboard boundKeyboard;
#endif
        private static void Readable(Text t, int minimum)
        {
            t.supportRichText = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minimum;
            t.resizeTextMaxSize = t.fontSize;
        }

        private GameObject RecordPage(string title)
        {
            var page = Group(title, content);
            Box(page.transform, "Panel", 36, 36, 1028, 688, Navy);
            Box(page.transform, "Blue edge", 36, 36, 670, 6, Ice);
            Box(page.transform, "Red edge", 706, 36, 358, 6, Coral);
            return page;
        }

        private void BuildRecords()
        {
            activeName = PlayerNames.Clean(PlayerPrefs.GetString(ProfileKey, ""));
            saveText = Label(resultPanel.transform, "", 225, 456, 650, 37, 19, Mint,
                FontStyle.Bold, TextAnchor.MiddleCenter);
            Readable(saveText, 14);
            retrySave = MakeButton(resultPanel.transform, "THỬ LƯU LẠI", 390, 588, 320, 41,
                () => { gameManager.Records.TrySave(); dirty = true; }, RecordBlue);
            retrySave.gameObject.SetActive(false);

            namePage = RecordPage("Tên võ sĩ");
            Transform t = namePage.transform;
            Label(t, "TÊN VÕ SĨ", 84, 62, 700, 62, 39, Color.white, FontStyle.Bold);
            MakeButton(t, "VỀ MENU", 807, 65, 204, 54, Back);
            Box(t, "Name field", 88, 143, 924, 74, Card);
            nameText = Label(t, "", 110, 143, 880, 74, 36, Ice, FontStyle.Bold, TextAnchor.MiddleCenter);
            Readable(nameText, 18);
            nameHint = Label(t, "", 85, 226, 930, 45, 20, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            Readable(nameHint, 15);
            // All buttons exist before MenuPointerInput.Start caches its targets (mouse and XR gaze).
            string[] keys = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM-_" };
            for (int line = 0; line < keys.Length; line++)
            {
                float x = 550 - (keys[line].Length * 89 - 8) * .5f;
                for (int i = 0; i < keys[line].Length; i++)
                {
                    char c = keys[line][i];
                    MakeButton(t, c.ToString(), x + 89 * i, 284 + 67 * line, 81, 57, () => AppendChar(c));
                }
            }
            MakeButton(t, "XÓA HẾT", 109, 557, 211, 55, () => { draft = ""; replaceName = false; UpdateName(); });
            MakeButton(t, "DẤU CÁCH", 331, 557, 438, 55, () => AppendChar(' '));
            MakeButton(t, "XÓA", 780, 557, 211, 55, Backspace);
            submitText = MakeButton(t, "XÁC NHẬN", 274, 631, 552, 62, ConfirmName,
                new Color(.06f,.37f,.77f)).GetComponentInChildren<Text>();

            listPage = RecordPage("Dữ liệu thi đấu");
            t = listPage.transform;
            listTitle = Label(t, "", 84, 63, 692, 58, 36, Color.white, FontStyle.Bold);
            Readable(listTitle, 18);
            returnText = MakeButton(t, "VỀ MENU", 782, 65, 230, 54, Back).GetComponentInChildren<Text>();
            listHint = Label(t, "", 88, 128, 930, 47, 21, Muted);
            Readable(listHint, 15);
            Box(t, "Column names", 86, 189, 928, 48, RecordBlue);
            for (int line = 0; line <= rows.Length; line++)
            {
                Transform parent = t;
                if (line > 0)
                {
                    int index = line - 1;
                    var row = MakeButton(t, "", 86, 244 + index * 60, 928, 54, () => OpenRoundDetails(index),
                        index % 2 == 0 ? Card : new Color(.095f,.14f,.216f));
                    row.gameObject.name = "Result " + line;
                    rows[index] = row;
                    parent = row.transform;
                }
                for (int col = 0; col < 6; col++)
                {
                    var label = Label(parent, "", 0, 0, 80, 45, line == 0 ? 18 : 21,
                        line == 0 ? Ice : Color.white, line == 0 ? FontStyle.Bold : FontStyle.Normal,
                        TextAnchor.MiddleCenter);
                    Readable(label, 13);
                    cells[line,col] = label;
                }
            }
            listMessage = Label(t, "", 105, 305, 890, 188, 24, Muted, FontStyle.Normal, TextAnchor.MiddleCenter);
            previous = MakeButton(t, "TRANG TRƯỚC", 86, 632, 260, 58, () => MovePage(-1));
            next = MakeButton(t, "TRANG SAU", 754, 632, 260, 58, () => MovePage(1));
            pageNumber = Label(t, "", 350, 632, 400, 58, 21, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            namePage.SetActive(false);
            listPage.SetActive(false);
        }

        private void RefreshRecords(bool inMenu)
        {
            if (inMenu && !enteredMenu) { screen = ScreenMode.Main; ReloadProfile(); }
            enteredMenu = inMenu;
            if (!inMenu) { screen = ScreenMode.Main; UnbindKeyboard(); }
            menu.SetActive(inMenu && screen == ScreenMode.Main && !Net.Panel);
            namePage.SetActive(inMenu && screen == ScreenMode.Name);
            listPage.SetActive(inMenu && screen != ScreenMode.Main && screen != ScreenMode.Name);
            if (gameManager.Match.Phase != MatchPhase.Finished) return;
            if (gameManager.InDuel)
            {
                saveText.text = "Trận PvP độc lập với bảng xếp hạng AI.";
                saveText.color = Mint;
                retrySave.gameObject.SetActive(false);
                return;
            }
            var rec = gameManager.Records;
            saveText.color = rec.Failed ? Coral : Mint;
            saveText.text = rec.Failed ? "Chưa lưu được trận. Hãy thử lại trước khi rời màn hình." :
                rec.Saved ? "Đã lưu kết quả cho " + activeName : "";
            retrySave.gameObject.SetActive(rec.Failed);
        }

        private void ReloadProfile()
        {
            bool named = activeName.Length != 0;
            profileLabel.text = named ? activeName + "     /     ĐỔI TÊN" : "NHẬP TÊN VÕ SĨ";
            bestScore.color = Muted;
            if (!named) { bestScore.text = "Nhập tên để lưu lịch sử từng trận."; return; }
            try
            {
                string[] stats = Database.Summary(activeName);
                bestScore.text = stats[0] + " trận     " + stats[1] + " thắng     Kỷ lục  " + stats[3] + " điểm";
            }
            catch (Exception ex)
            {
                DatabaseError(ex);
                bestScore.color = Coral;
                bestScore.text = "Không đọc được CSDL trên thiết bị.";
            }
        }

        private void StartNamedMatch()
        {
            if (activeName.Length == 0) { EditName(AfterName.Start); return; }
            if (gameManager.Match.Phase != MatchPhase.Menu) return;
            gameManager.Records.Arm(activeName);
            gameManager.StartMatch();
            RefreshRecords(false);
        }

        private void EditName(AfterName after)
        {
            afterName = after;
            draft = activeName;
            replaceName = draft.Length > 0;
            screen = ScreenMode.Name;
            submitText.text = after == AfterName.Start ? "BẮT ĐẦU TRẬN" : after == AfterName.History ? "XEM LỊCH SỬ" : "XÁC NHẬN";
            UpdateName();
            RefreshRecords(true);
        }

        private void UpdateName(string warning = null)
        {
            nameText.text = draft.Length == 0 ? "Nhập tên của bạn" : draft;
            nameText.color = draft.Length == 0 ? Muted : Ice;
            nameHint.color = warning != null ? Coral : Muted;
            nameHint.text = warning ?? (replaceName ? "Gõ để thay tên hiện tại. Tên trùng sẽ dùng chung lịch sử." :
                IsWorldSpace ? "Nhìn vào phím và nhấn A hoặc X. Tối đa 18 ký tự." :
                "Gõ hoặc dán tên bằng Ctrl + V. Tối đa 18 ký tự. Nhấn Enter để xác nhận.");
        }

        private void AppendChar(char c)
        {
            if (screen != ScreenMode.Name || char.IsControl(c) || char.IsSurrogate(c)) return;
            if (!(char.IsLetterOrDigit(c) || char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark ||
                  " _-.’'".IndexOf(c) >= 0)) { UpdateName("Ký tự này không dùng được trong tên."); return; }
            if (replaceName) { draft = ""; replaceName = false; }
            if (c == ' ' && (draft.Length == 0 || draft.EndsWith(" "))) return;
            string value = (draft + c).Normalize();
            if (value.Length <= PlayerNames.Limit) { draft = value; UpdateName(); }
            else UpdateName("Tên dài tối đa 18 ký tự.");
        }

        private void Backspace()
        {
            replaceName = false;
            if (draft.Length > 0) draft = draft.Substring(0, draft.Length - 1);
            UpdateName();
        }

        private void ConfirmName()
        {
            if (screen != ScreenMode.Name) return;
            string name = PlayerNames.Clean(draft);
            if (name.Length == 0) { UpdateName("Nhập ít nhất một chữ cái hoặc chữ số, tối đa 18 ký tự."); return; }
            activeName = name;
            PlayerPrefs.SetString(ProfileKey, name);
            PlayerPrefs.Save();
            UnbindKeyboard();
            screen = ScreenMode.Main;
            ReloadProfile();
            RefreshRecords(true);
            if (afterName == AfterName.Start) StartNamedMatch();
            else if (afterName == AfterName.History) ShowHistory();
        }

        private void RecordInput()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (Net.Panel && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Net.Back();
                dirty = true;
                return;
            }
            if (boundKeyboard != null && (kb != boundKeyboard || screen != ScreenMode.Name)) UnbindKeyboard();
            if (gameManager.Match.Phase != MatchPhase.Menu || screen == ScreenMode.Main || kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Back(); return; }
            if (screen != ScreenMode.Name) return;
            if (boundKeyboard == null) { boundKeyboard = kb; kb.onTextInput += AppendChar; }
            if (kb.ctrlKey.isPressed && kb.vKey.wasPressedThisFrame)
            {
                string pasted = PlayerNames.Clean(GUIUtility.systemCopyBuffer);
                if (pasted.Length == 0) UpdateName("Tên đã dán không hợp lệ. Kiểm tra lại tên và độ dài.");
                else { replaceName = false; draft = pasted; UpdateName(); }
            }
            if (kb.backspaceKey.wasPressedThisFrame) Backspace();
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) ConfirmName();
#endif
        }

        private void UnbindKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            if (boundKeyboard != null) boundKeyboard.onTextInput -= AppendChar;
            boundKeyboard = null;
#endif
        }

        private void Back()
        {
            UnbindKeyboard();
            if (screen == ScreenMode.Rounds)
            {
                screen = ScreenMode.History; pageIndex = historyIndex; LoadList(); return;
            }
            screen = ScreenMode.Main;
            RefreshRecords(true);
        }

        private void ShowHistory()
        {
            if (activeName.Length == 0) { EditName(AfterName.History); return; }
            screen = ScreenMode.History; pageIndex = 0; LoadList();
        }

        private void ShowRanks()
        {
            screen = ScreenMode.Ranks; pageIndex = 0; LoadList();
        }

        private void MovePage(int delta)
        {
            if (delta < 0 && pageIndex == 0 || delta > 0 && !next.interactable) return;
            pageIndex += delta;
            LoadList();
        }

        private void OpenRoundDetails(int index)
        {
            if (screen != ScreenMode.History || resultRows == null || index >= resultRows.Count) return;
            var item = resultRows[index];
            historyIndex = pageIndex;
            selectedId = item[0];
            selectedTitle = activeName + "    /    " + LocalTime(item[1]) + "    /    " + Result(item)
                + "    " + item[4] + " – " + item[5];
            screen = ScreenMode.Rounds; pageIndex = 0; LoadList();
        }

        private static string LocalTime(string raw)
        {
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time))
                return time.ToLocalTime().ToString("dd/MM/yyyy  HH:mm", CultureInfo.InvariantCulture);
            return raw;
        }

        private static string Result(string[] r)
        {
            if (r[7] == "DoubleKnockout") return "Hòa cùng KO";
            string outcome = r[6] == "Player" ? "Thắng" : r[6] == "Enemy" ? "Thua" : "Hòa";
            return outcome + (r[7] == "Knockout" ? " KO" : " điểm");
        }

        private static string DifficultyLabel(string value) =>
            value == "Easy" ? "Dễ" : value == "Normal" ? "Vừa" : "Khó";

        private static void DatabaseError(Exception ex) =>
            Debug.LogWarning("VR Boxing – SQLite: " + ex.Message);

        private void LayoutColumns(int[] widths, string[] headings)
        {
            for (int line = 0; line <= rows.Length; line++)
            {
                int x = line == 0 ? 86 : 0;
                for (int col = 0; col < 6; col++)
                {
                    Text item = cells[line,col];
                    item.gameObject.SetActive(col < headings.Length);
                    if (col >= headings.Length) continue;
                    var rect = item.rectTransform;
                    rect.anchoredPosition = new Vector2(x + 5, line == 0 ? -189 : 0);
                    rect.sizeDelta = new Vector2(widths[col] - 10, line == 0 ? 48 : 54);
                    if (line == 0) item.text = headings[col];
                    x += widths[col];
                }
            }
        }

        private void LoadList()
        {
            const int size = MatchDatabase.PageSize;
            bool ranks = screen == ScreenMode.Ranks;
            bool details = screen == ScreenMode.Rounds;
            RefreshRecords(true);
            returnText.text = details ? "VỀ LỊCH SỬ" : "VỀ MENU";
            listTitle.text = ranks ? "BẢNG XẾP HẠNG" : details ? "CHI TIẾT TỪNG HIỆP" : "LỊCH SỬ THI ĐẤU";
            listHint.text = ranks ? "Xếp theo điểm cao nhất trong một trận, sau đó đến số trận thắng và tỷ lệ thắng."
                : details ? selectedTitle : activeName + "     /     Chọn một trận để xem điểm và máu từng hiệp.";
            foreach (var row in rows) row.gameObject.SetActive(false);
            previous.interactable = pageIndex > 0;
            next.interactable = false;
            pageNumber.text = "Trang " + (pageIndex + 1);
            if (ranks) LayoutColumns(new[] {82, 304, 105, 115, 152, 170},
                new[] {"HẠNG", "VÕ SĨ", "TRẬN", "THẮNG", "TỶ LỆ THẮNG", "ĐIỂM CAO NHẤT"});
            else if (details) LayoutColumns(new[] {108, 208, 190, 212, 210},
                new[] {"HIỆP", "ĐIỂM BẠN", "ĐIỂM AI", "HP BẠN CUỐI HIỆP", "HP AI CUỐI HIỆP"});
            else LayoutColumns(new[] {235, 140, 100, 170, 191, 92},
                new[] {"THỜI GIAN", "ĐỘ KHÓ", "HIỆP", "BẠN – AI", "KẾT QUẢ", ""});
            try
            {
                int start = pageIndex * size;
                resultRows = ranks ? Database.Rankings(pageIndex) : details ?
                    Database.Rounds(activeName, selectedId) : Database.History(activeName, pageIndex);
                int offset = details ? start : 0;
                int count = Math.Min(size, resultRows.Count - offset);
                next.interactable = resultRows.Count - offset > size;
                listMessage.color = Muted;
                listMessage.text = count > 0 ? "" : ranks ? "Chưa có kết quả nào trên thiết bị này." :
                    details ? "Không tìm thấy thông tin hiệp." : "Chưa có trận nào. Hoàn thành một trận để lưu kết quả.";
                for (int i = 0; i < count; i++)
                {
                    string[] item = resultRows[offset + i];
                    bool mine = ranks && PlayerNames.Key(item[0]) == PlayerNames.Key(activeName);
                    string[] values;
                    if (ranks) values = new[] { (start+i+1).ToString(), item[0], item[1], item[2],
                        item[3].Replace('.', ',') + "%", item[4] };
                    else if (details) values = item;
                    else values = new[] { LocalTime(item[1]), DifficultyLabel(item[2]), item[3],
                        item[4] + " – " + item[5], Result(item), "Xem" };
                    Button row = rows[i];
                    row.gameObject.SetActive(true);
                    row.interactable = !ranks && !details;
                    row.image.color = mine ? RecordBlue : i % 2 == 0 ? Card : new Color(.095f,.14f,.216f);
                    for (int col = 0; col < values.Length; col++)
                    {
                        var cell = cells[i+1,col];
                        cell.text = values[col];
                        cell.color = mine ? Ice : Color.white;
                        cell.fontStyle = mine ? FontStyle.Bold : FontStyle.Normal;
                        if (ranks && col == 5) cell.color = Mint;
                        if (!ranks && !details && col == 4)
                            cell.color = item[6] == "Player" ? Mint : item[6] == "Enemy" ? Coral : Muted;
                        if (!ranks && !details && col == 5) cell.color = Ice;
                    }
                }
            }
            catch (Exception ex)
            {
                DatabaseError(ex);
                resultRows = null;
                listMessage.color = Coral;
                listMessage.text = "Không đọc được dữ liệu. Kiểm tra quyền truy cập và mở lại mục này.";
            }
        }
    }
}
