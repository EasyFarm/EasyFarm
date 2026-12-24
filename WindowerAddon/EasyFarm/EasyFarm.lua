_addon.name = 'EasyFarm'
_addon.author = 'EasyFarm'
_addon.version = '1.0'
_addon.commands = {'easyfarm'}

-- Forwards the chat log to the EasyFarm application so actions can react to it.
-- EasyFarm loads this addon and sends: //easyfarm connect <port> <token>
-- Datagrams (loopback UDP): EF1|<token>|H|  greeting,  EF1|<token>|C|<text>  chat line

local socket = require('socket')

local udp = assert(socket.udp())
udp:settimeout(0)

local port = nil
local token = nil

local function send(kind, text)
    if port then
        udp:sendto('EF1|' .. token .. '|' .. kind .. '|' .. text, '127.0.0.1', port)
    end
end

windower.register_event('addon command', function(command, new_port, new_token)
    command = command and command:lower()
    if command == 'connect' and tonumber(new_port) and new_token then
        port, token = tonumber(new_port), new_token
        send('H', '')
    elseif command == 'disconnect' then
        port, token = nil, nil
    end
end)

windower.register_event('incoming text', function(original)
    if original and original ~= '' then
        send('C', original:sub(1, 1000))
    end
end)
