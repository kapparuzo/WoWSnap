local _, bridge = ...
local prefix = "WoWSnap1"
local photo = C_PhotoSharing
local events = CreateFrame("Frame")
local window = CreateFrame("Frame", "WoWSnapWindow", UIParent, "BasicFrameTemplateWithInset")
window:SetSize(540, 430)
window:SetPoint("CENTER")
window.TitleText:SetText("WoWSnap")
window:EnableMouse(true)
window:SetMovable(true)
window:SetClampedToScreen(true)
local titleBar = CreateFrame("Frame", nil, window)
titleBar:SetPoint("TOPLEFT", 3, -2)
titleBar:SetPoint("TOPRIGHT", -30, -2)
titleBar:SetHeight(21)
titleBar:EnableMouse(true)
titleBar:RegisterForDrag("LeftButton")
titleBar:SetScript("OnDragStart", function() window:StartMoving() end)
local function stopMoving() window:StopMovingOrSizing() end
titleBar:SetScript("OnDragStop", stopMoving)
titleBar:SetScript("OnHide", stopMoving)
window:Hide()

local preview = window:CreateTexture(nil, "ARTWORK")
preview:SetPoint("TOP", 0, -35)
local imported = window:CreateTexture(nil, "ARTWORK")
imported:SetPoint("TOP", 0, -35)
imported:SetSize(510, 255)
imported:Hide()
local grid, edit, outgoing, captured, reading
local function clearPreview()
    if grid then grid:Hide() end
    if edit then edit:Hide() end
    reading = false
    captured = false
    bridge.stop()
    outgoing = nil
    imported:Hide()
    preview:Hide()
    preview:SetTexture(nil)
end
local function label(y)
    local text = window:CreateFontString(nil, "OVERLAY", "GameFontHighlight")
    text:SetPoint("TOP", 0, y)
    text:SetWidth(500)
    return text
end
local status = label(-315)
local friends = label(-345)
status:SetText("Bereit zur Aufnahme")
local function button(text, x, action)
    local b = CreateFrame("Button", nil, window, "UIPanelButtonTemplate")
    b:SetSize(158, 26)
    b:SetPoint("BOTTOM", x, 15)
    b:SetText(text)
    b:SetScript("OnClick", action)
end

local area=CreateFrame("Frame",nil,window)
area:SetSize(464,261)
area:SetPoint("TOP",0,-35)
local pending, sequence = nil, 0
local fileReason
local previewAPI, readyEvent
local reportReady = pcall(events.RegisterEvent, events, "REPORT_SCREENSHOT_READY")
local function previewUnavailable()
    if not photo then
        return "Die Foto-Schnittstelle fehlt."
    end
    if type(photo.TakePhoto) ~= "function" or type(photo.SetScreenshotPreviewTexture) ~= "function" then
        return "Die Vorschaufunktionen fehlen."
    end
end
local function finish(message)
    pending = nil
    status:SetText(message)
    window:Show()
end
button("Snap aufnehmen", -165, function()
    if pending then return end
    sequence = sequence + 1
    local shot = sequence
    fileReason = previewUnavailable()
    previewAPI, readyEvent = photo, "PHOTO_SHARING_SCREENSHOT_READY"
    local enabledOK, enabled = pcall(function() return photo.IsEnabled() end)
    if (fileReason or not enabledOK or not enabled) and reportReady and C_ReportSystem
        and type(C_ReportSystem.TakeReportScreenshot) == "function"
        and type(C_ReportSystem.SetScreenshotPreviewTexture) == "function"
        and not (ReportFrame and ReportFrame:IsShown()) then
        previewAPI, readyEvent = C_ReportSystem, "REPORT_SCREENSHOT_READY"
        fileReason = nil
    end
    if fileReason or (previewAPI == photo and (not enabledOK or not enabled)) then finish("Fotovorschau nicht verfügbar.") return end
    pending = "photo"
    clearPreview()
    window:Hide()
    if WoWSnapRelayPeer then
        bridge.signal(1,shot)
        C_Timer.After(0.5,function() if sequence==shot then bridge.stop() end end)
    end
    -- Keep the game window clear until the companion has sampled the falling edge.
    C_Timer.After(WoWSnapRelayPeer and 0.8 or 0.1, function()
        if sequence ~= shot or not pending then return end
        local capture = previewAPI == photo and photo.TakePhoto or previewAPI.TakeReportScreenshot
        local success = pcall(capture)
        if not success then finish("Aufnahme vom Client abgelehnt.") end
    end)
    C_Timer.After(2, function()
        if sequence == shot and pending == "photo" then
            finish("Kein Vorschaubild vom Client erhalten.")
        end
    end)
    C_Timer.After(8, function()
        if sequence == shot and pending then finish("Keine Rückmeldung zur Aufnahme.") end
    end)
end)

local known, reachable, scan = {}, {}, 0
local function listContacts()
    local contacts = {}
    for i = 1, C_FriendList.GetNumFriends() do
        local f = C_FriendList.GetFriendInfoByIndex(i)
        if f and f.connected and f.name then contacts["w:" .. f.name] = f.name end
    end
    for i = 1, BNGetNumFriends() do
        for j = 1, C_BattleNet.GetFriendNumGameAccounts(i) do
            local g = C_BattleNet.GetFriendGameAccountInfo(i, j)
            if g and g.isOnline and g.clientProgram == "WoW" and g.gameAccountID then
                contacts["b:" .. g.gameAccountID] = g.characterName or "WoW-Freund"
            end
        end
    end
    return contacts
end
local function send(key, message)
    local target = key:sub(3)
    if key:sub(1, 2) == "b:" then
        pcall(C_BattleNet.SendGameData, tonumber(target), prefix, message)
    else
        pcall(C_ChatInfo.SendAddonMessage, prefix, message, "WHISPER", target)
    end
end
grid = CreateFrame("Frame", nil, window)
grid:SetSize(432,243)
grid:SetPoint("TOP",0,-35)
local tiles = {}
local function draw(data)
    clearPreview()
    for i = 1, 1296 do
        local tile = tiles[i]
        if not tile then
            tile = grid:CreateTexture(nil,"ARTWORK")
            tile:SetSize(9,9)
            tile:SetPoint("TOPLEFT", ((i-1)%48)*9, -math.floor((i-1)/48)*9)
            tiles[i] = tile
        end
        local n = tonumber(data:sub(i*3-2,i*3),16)
        tile:SetColorTexture(math.floor(n/256)/15, math.floor(n/16)%16/15, (n%16)/15)
    end
    grid:Show()
    window:Show()
end
edit = CreateFrame("EditBox",nil,window,"InputBoxTemplate")
edit:SetSize(400,28)
edit:SetPoint("CENTER")
edit:SetAutoFocus(false)
edit:SetMaxLetters(4000)
edit:Hide()
local inbox, sending
edit:SetScript("OnEnterPressed",function(self)
    local data = self:GetText()
    if #data ~= 3888 or data:find("[^0-9a-f]") then status:SetText("Bildcode ungültig.") return end
    self:Hide()
    draw(data)
    outgoing = data
    status:SetText("Zum Teilen: /wowsnap senden Charaktername")
end)
edit:SetScript("OnEscapePressed",function(self) self:Hide() end)
local assemblies = {}
local function receive(key,msg)
    local id, part, data = msg:match("^P(%d+),(%d+),([0-9a-f]+)$")
    if not id or #id > 12 or #part > 2 then return end
    part = tonumber(part)
    if part < 1 or part > 18 or #data ~= 216 then return end
    local packet = assemblies[key]
    if not packet then
        local name = listContacts()[key]
        if not name then return end
        packet = {id=id, parts={}, count=0, name=name}
        assemblies[key] = packet
        C_Timer.After(40,function() if assemblies[key]==packet then assemblies[key]=nil end end)
    end
    if packet.id ~= id or packet.parts[part] then return end
    packet.parts[part]=data
    packet.count=packet.count+1
    if packet.count==18 then
        assemblies[key]=nil
        if inbox then return end
        inbox=table.concat(packet.parts)
        print("WoWSnap: Snap von "..packet.name.." mit /wowsnap öffnen einmal ansehen.")
    end
end
local function transferCommand(command)
    if command=="import" then
        if pending then return true end
        clearPreview()
        window:Show()
        edit:SetText("")
        edit:Show()
        edit:SetFocus()
        status:SetText("Bildcode einfügen und Enter drücken.")
    elseif command=="öffnen" or command=="oeffnen" then
        if not inbox or pending then print("WoWSnap: Kein Snap zum Öffnen bereit.") return true end
        draw(inbox)
        inbox=nil
        status:SetText("Empfangener Snap – zum Beenden Fenster schließen.")
    elseif command:match("^senden%s+") then
        local name=command:match("^senden%s+(.+)$")
        local target
        for key, friend in pairs(reachable) do
            if friend:lower()==name:lower() then target=key break end
        end
        if not target or not outgoing or sending then
            print("WoWSnap: Bild importieren, Freunde prüfen und einen erreichbaren Namen wählen.")
            return true
        end
        local data=outgoing
        local id=tostring(math.floor(GetTime()*1000))
        sending=true
        for i=1,18 do
            local message="P"..id..","..i..","..data:sub((i-1)*216+1,i*216)
            local last=i==18
            C_Timer.After((i-1)*0.5,function()
                send(target,message)
                if last then sending=nil end
            end)
        end
        print("WoWSnap: Übertragung an "..name.." gestartet.")
    else return false end
    return true
end

window:HookScript("OnHide",function() grid:Hide() edit:Hide() outgoing=nil end)
local lastScan = -100
local function refresh()
    if GetTime() - lastScan < 5 then return end
    lastScan = GetTime()
    scan = scan + 1
    local generation = scan
    known, reachable = listContacts(), {}
    friends:SetText("Suche erreichbare Freunde …")
    local n = 0
    for key in pairs(known) do
        local peer = key
        C_Timer.After(n * 0.4, function()
            if scan == generation then send(peer, "Q" .. generation) end
        end)
        n = n + 1
    end
    C_Timer.After(n * 0.4 + 4, function()
        if scan == generation and not next(reachable) then friends:SetText("Keine Freunde mit WoWSnap erreichbar.") end
    end)
end
local routes, selected, openSequence = {}, nil, 0
window:HookScript("OnHide",function() reading=false captured=false bridge.stop() end)
if WoWSnapRelayPeer then
    local function control(text,x,onClick)
        local b=CreateFrame("Button",nil,window,"UIPanelButtonTemplate")
        b:SetSize(155,24)
        b:SetPoint("BOTTOM",x,48)
        b:SetText(text)
        b:SetScript("OnClick",onClick)
        return b
    end
    control("Empfänger wählen",-165,function(self)
        local keys={}
        for key in pairs(reachable) do if routes[key] then keys[#keys+1]=key end end
        table.sort(keys)
        if #keys==0 then selected=nil self:SetText("Empfänger wählen") refresh() return end
        local index=1
        for i,key in ipairs(keys) do if key==selected then index=i%#keys+1 break end end
        selected=keys[index]
        self:SetText(reachable[selected])
    end)
    control("Snap senden",0,function()
        if not captured or not selected or not reachable[selected] or not routes[selected] then
            status:SetText("Erst aufnehmen, Freunde prüfen und Empfänger wählen.")
            return
        end
        local sentShot=sequence
        bridge.signal(2,sequence,routes[selected])
        status:SetText("Sendeauftrag an die Hintergrund-App übergeben.")
        C_Timer.After(1.2,function() if captured and sequence==sentShot then bridge.stop() end end)
    end)
    control("Eingang öffnen",165,function()
        if pending then return end
        clearPreview()
        openSequence=(openSequence+1)%256
        reading=true
        bridge.signal(3,openSequence,0,area)
        status:SetText("Posteingang – zum Beenden Fenster schließen.")
    end)
    area:SetScript("OnUpdate",function()
        if reading then bridge.signal(3,openSequence,0,area) end
    end)
end
button("Freunde prüfen", 0, refresh)
button("Verwerfen", 165, function()
    clearPreview()
    status:SetText("Bereit zur Aufnahme")
end)
BINDING_HEADER_WOWSNAP = "WoWSnap"
BINDING_NAME_WOWSNAP_OPEN = "WoWSnap öffnen"
function WoWSnap_Toggle()
    if pending then return end
    if window:IsShown() then window:Hide() else window:Show() end
end
SLASH_WOWSNAP1 = "/wowsnap"
SlashCmdList.WOWSNAP = function(command)
    local imageId = command:match("^testbild ([0-9a-f]+)$")
    if imageId and #imageId == 32 and not pending then
        clearPreview()
        imported:SetSize(464,261)
        imported:SetTexCoord(0,1280/2048,0,720/1024)
        imported:SetTexture("Interface\\AddOns\\WoWSnap\\Incoming\\" .. imageId .. ".tga")
        imported:Show()
        finish("Empfangstest – ist das Motiv sichtbar?")
        return
    end
    if transferCommand(command) then return end
    if command == "diagnose" then
        if not preview:IsShown() or not readyEvent or pending then
            print("WoWSnap: Zuerst einen Snap aufnehmen und die Vorschau abwarten.")
            return
        end
        print("WoWSnap: " .. readyEvent)
        for _, method in ipairs({"GetTexture", "GetTextureFileID", "GetTextureFilePath"}) do
            local ok, value = pcall(function() return tostring(preview[method](preview)) end)
            print(method .. " = " .. (ok and value or "nicht lesbar"))
        end
        return
    end
    if command == "referenz" then
        if pending then return end
        clearPreview()
        imported:SetTexture(nil)
        local ok, assigned = pcall(imported.SetTexture, imported, "DrawInternalScreenshotCapture_0")
        if ok and assigned then imported:Show() end
        finish(ok and assigned and "Vergleich: Bild unter der Texturreferenz" or "Texturreferenz nicht geladen")
        return
    end
    if command ~= "bild" then WoWSnap_Toggle() return end
    if pending then return end
    clearPreview()
    imported:SetSize(510,255)
    imported:SetTexCoord(0,1,0,1)
    imported:SetTexture("Interface\\AddOns\\WoWSnap\\LocalPreview.tga")
    imported:Show()
    finish("Importiertes Beispielbild")
end

local launcher = CreateFrame("Button", "WoWSnapMinimapButton", Minimap)
launcher:SetSize(32, 32)
launcher:SetPoint("CENTER", Minimap, "TOPLEFT", 11, -11)
launcher:SetFrameStrata("MEDIUM")
launcher:SetFrameLevel(Minimap:GetFrameLevel() + 8)
local icon = launcher:CreateTexture(nil, "ARTWORK")
icon:SetSize(20, 20)
icon:SetPoint("CENTER")
icon:SetTexture("Interface\\Icons\\INV_Misc_Spyglass_03")
local ring = launcher:CreateTexture(nil, "OVERLAY")
ring:SetTexture("Interface\\Minimap\\MiniMap-TrackingBorder")
ring:SetSize(54, 54)
ring:SetPoint("TOPLEFT")
launcher:SetHighlightTexture("Interface\\Minimap\\UI-Minimap-ZoomButton-Highlight")
launcher:SetScript("OnClick", WoWSnap_Toggle)
launcher:SetScript("OnEnter", function(self)
    GameTooltip:SetOwner(self, "ANCHOR_LEFT")
    GameTooltip:SetText("WoWSnap")
    GameTooltip:Show()
end)
launcher:SetScript("OnLeave", function() GameTooltip:Hide() end)

events:SetScript("OnEvent", function(_, event, p, msg, channel, sender)
    if event == readyEvent and pending == "photo" then
        local w, h = GetPhysicalScreenSize()
        local scale = math.min(510 / w, 265 / h)
        preview:SetSize(w * scale, h * scale)
        local ok = pcall(previewAPI.SetScreenshotPreviewTexture, preview)
        if ok then preview:Show() captured=true end
        finish(ok and "Snap-Vorschau" or "Vorschau vom Client abgelehnt.")
    elseif p == prefix and type(msg) == "string" and sender then
        local bn = event == "BN_CHAT_MSG_ADDON"
        if not bn and channel ~= "WHISPER" then return end
        local key = (bn and "b:" or "w:") .. sender
        if msg:sub(1,1) == "P" then receive(key,msg) return end
        if msg:match("^Q%d+$") and #msg <= 12 then
            local contacts = listContacts()
            if contacts[key] then
                send(key, "A" .. msg:sub(2))
                if WoWSnapRelayPeer then send(key,"R"..msg:sub(2)..","..WoWSnapRelayPeer) end
            end
        elseif msg:match("^R%d+,%d+$") and known[key] then
            local gen,peer=msg:match("^R(%d+),(%d+)$")
            peer=tonumber(peer)
            if tonumber(gen)==scan and peer>=1 and peer<=254 then routes[key]=peer end
        elseif msg == "A" .. scan and known[key] then
            reachable[key] = known[key]
            local names = {}
            for _, name in pairs(reachable) do names[#names + 1] = name end
            table.sort(names)
            friends:SetText("Erreichbar: " .. table.concat(names, ", "))
        end
    end
end)
C_ChatInfo.RegisterAddonMessagePrefix(prefix)
for _, event in ipairs({"PHOTO_SHARING_SCREENSHOT_READY", "CHAT_MSG_ADDON", "BN_CHAT_MSG_ADDON"}) do
    pcall(events.RegisterEvent, events, event)
end
