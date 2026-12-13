/** slskd's connection to the Soulseek network; NotConfigured when the server has no slskd */
export type SoulseekState = 'NotConfigured' | 'Connected' | 'Connecting' | 'Disconnected' | 'Unreachable'
