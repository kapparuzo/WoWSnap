-- Screen coordinates in physical client pixels. Each byte uses eight luminance cells.
local _, bridge = ...
local strip = CreateFrame("Frame", nil, UIParent)
strip:SetFrameStrata("TOOLTIP")
strip:SetScale(UIParent:GetHeight() / select(2,GetPhysicalScreenSize()))
strip:SetSize(300,8)
strip:SetPoint("TOPLEFT",UIParent,"TOPLEFT",0,0)
strip:Hide()
local cells = {}
for i=0,74 do
    local t = strip:CreateTexture(nil,"OVERLAY")
    t:SetPoint("TOPLEFT",i*4,0)
    t:SetSize(4,8)
    cells[i]=t
end
cells[0]:SetColorTexture(1,0,1)
cells[1]:SetColorTexture(0,1,1)
cells[2]:SetColorTexture(1,1,0)
local previous
function bridge.signal(mode, sequence, peer, frame)
    local x,y,w,h=0,0,0,0
    if frame then
        local scale=frame:GetEffectiveScale()/UIParent:GetEffectiveScale() * select(2,GetPhysicalScreenSize())/UIParent:GetHeight()
        local _,screenHeight=GetPhysicalScreenSize()
        x=math.floor(frame:GetLeft()*scale+0.5)
        y=math.floor(screenHeight-frame:GetTop()*scale+0.5)
        w=math.floor(frame:GetWidth()*scale+0.5)
        h=math.floor(frame:GetHeight()*scale+0.5)
    end
    local scale=UIParent:GetEffectiveScale()
    if previous and strip:IsShown() and previous[1]==mode and previous[2]==sequence and
        previous[3]==peer and previous[4]==x and previous[5]==y and previous[6]==w and previous[7]==scale then return end
    previous={mode,sequence,peer,x,y,w,scale}
    -- Store position in physical pixels and use a fixed 16:9 display area.
    local bytes={mode,sequence%256,peer or 0,math.floor(x/256),x%256,math.floor(y/256),y%256,math.floor(w/256),w%256}
    for j,v in ipairs(bytes) do
        for k=0,7 do
            local bit=math.floor(v/2^k)%2
            cells[3+(j-1)*8+k]:SetColorTexture(bit,bit,bit)
        end
    end
    strip:SetScale(UIParent:GetHeight() / select(2,GetPhysicalScreenSize()))
    strip:Show()
end
function bridge.stop() strip:Hide() end
