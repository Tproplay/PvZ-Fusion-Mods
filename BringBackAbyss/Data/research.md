The `Advanture/Window` object in [ChallengeMenu.prefab](file:///c:/Users/Tproplay/Desktop/Programming/REA/Projects/Pvz%20Fusion%203.4.2/AssetRipper/ExportedProject/Assets/Resources/ui/prefabs/ChallengeMenu.prefab) has a **`BoxCollider2D`** and a **`FirstBtns`** component (which inherits from **`UIBtn`**).

When the mouse hovers over/leaves it, Unity invokes `UIBtn`'s mouse callbacks:

### On Hover (`UIBtn.OnMouseEnter`)
1. Swaps the `Image.sprite` on `Window` from `originSprite` (`Challenge_Window`) to **`highLightSprite`**:
   - Sprite: [Challenge_Window_Highlight.asset](file:///c:/Users/Tproplay/Desktop/Programming/REA/Projects/Pvz%20Fusion%203.4.2/AssetRipper/ExportedProject/Assets/Resources/ui/spirte/gamemenu/Challenge_Window_Highlight.asset)
   - Texture: [Challenge_Window_Highlight.png](file:///c:/Users/Tproplay/Desktop/Programming/REA/Projects/Pvz%20Fusion%203.4.2/AssetRipper/ExportedProject/Assets/Resources/ui/spirte/gamemenu/Challenge_Window_Highlight.png)
2. Calls `CursorChange.SetClickCursor()` to switch the cursor to the clickable hand icon.

### On Exit (`UIBtn.OnMouseExit`)
1. Restores `Image.sprite` back to `originSprite` (`Challenge_Window`).
2. Resets `rectTransform.anchoredPosition` (pointing to the parent `Advanture` `RectTransform`) back to `originPosition` (saved in `Awake()`).
3. Calls `CursorChange.SetDefaultCursor()` to restore the default cursor.

*(No scale, tint, or animation changes happen on hover — only the sprite swap, cursor change, and position reset on exit in case the button was pressed.)*