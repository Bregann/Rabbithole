import Button from '@/components/common/Button'
import Chip from '@/components/common/Chip'
import AccountBadge from '@/components/layout/AccountBadge'
import BackButton from '@/components/library/BackButton'
import AccentSwatch from '@/components/settings/AccentSwatch'
import DesktopUpdateRow from '@/components/settings/DesktopUpdateRow'
import SettingRow from '@/components/settings/SettingRow'
import SettingsSection from '@/components/settings/SettingsSection'
import ThemeSwatch from '@/components/settings/ThemeSwatch'
import StatusPill from '@/components/requests/StatusPill'
import TextInputModal from '@/components/modals/TextInputModal'
import ConfirmModal from '@/components/modals/ConfirmModal'
import { cacheManager } from '@/cache/cacheManager'
import { AccentName, ThemeName, accentLabels, themePalettes } from '@/constants/theme'
import { useAuth } from '@/context/authContext'
import { preloadOptions, useDeviceSettings } from '@/context/deviceSettingsContext'
import { useTheme } from '@/context/themeContext'
import { downloadManager } from '@/downloads/downloadManager'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { accountSettingsQuery, discordSettingsQuery, discoverFeaturesQuery, notForMeQuery, requestsQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { notForMeCountLabel } from '@/helpers/ui/feedbackHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { formatBytes } from '@/helpers/ui/formatHelper'
import { qualityDescriptions, qualityLabels } from '@/helpers/ui/playerHelper'
import { allowanceLabel, canReconnectSoulseek, soulseekHint, soulseekStateLabel, soulseekStateTone } from '@/helpers/ui/requestHelper'
import { volumeModeDescriptions, volumeModes } from '@/helpers/ui/volumeHelper'
import { useSoulseekStatus } from '@/hooks/requests/useSoulseekStatus'
import { canShowDesktopUpdates, useDesktopUpdates } from '@/hooks/desktop/useDesktopUpdates'
import { canShowOnDiscord } from '@/hooks/player/useDiscordPresence'
import { useDownloadQuality } from '@/hooks/downloads/useDownloadQuality'
import { useDownloads } from '@/hooks/downloads/useDownloads'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { UpdateListenBrainzUsernameRequest } from '@/interfaces/api/settings/UpdateListenBrainzUsernameRequest'
import { UpdateRadioSettingsRequest } from '@/interfaces/api/settings/UpdateRadioSettingsRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { makeSettingsStyles } from '@/styles/settingsStyles'
import { useQuery } from '@tanstack/react-query'
import Constants from 'expo-constants'
import { useState } from 'react'
import { useRouter } from 'expo-router'
import { ScrollView, Switch, Text, View } from 'react-native'

const qualities: StreamQuality[] = ['Original', 'High', 'Medium', 'Low']

export default function SettingsScreen() {
  const styles = useThemedStyles(makePageStyles)
  const settingsStyles = useThemedStyles(makeSettingsStyles)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const router = useRouter()
  const { user, logout } = useAuth()
  const { theme, themeName, accentName, followSystem, setThemeName, setAccentName, setFollowSystem } = useTheme()
  const { quality, preloadCount, volumeMode, discordPresence, setQuality, setPreloadCount, setVolumeMode, setDiscordPresence } = useDeviceSettings()
  const { data: accountSettings } = useQuery(accountSettingsQuery())
  // Only the desktop app can reach Discord, and only once the server has a Discord application set up
  const { data: discordSettings } = useQuery({ ...discordSettingsQuery(), enabled: canShowOnDiscord })
  const discordReady = discordSettings !== undefined && discordSettings.clientId !== null
  const desktopUpdates = useDesktopUpdates()
  const { data: notForMe } = useQuery(notForMeQuery())
  const [editingListenBrainz, setEditingListenBrainz] = useState(false)
  const [removingDownloads, setRemovingDownloads] = useState(false)
  const downloads = useDownloads()
  const downloadQuality = useDownloadQuality()
  const { data: freeBytes } = useQuery({ queryKey: [QueryKeys.DownloadFreeSpace, downloads.totalBytes], queryFn: () => downloadManager.freeBytes(), enabled: downloadManager.isSupported() })
  const listenBrainzUsername = accountSettings?.listenBrainzUsername ?? null
  const { data: features } = useQuery(discoverFeaturesQuery())
  const { data: requests } = useQuery({ ...requestsQuery(), enabled: features?.requestsEnabled === true, refetchInterval: false })
  const soulseek = useSoulseekStatus(features?.soulseekStatusEnabled === true)

  const updateListenBrainz = useMutationPost<UpdateListenBrainzUsernameRequest, void>({
    url: '/api/Settings/UpdateListenBrainzUsername',
    invalidateQueries: [[QueryKeys.AccountSettings], [QueryKeys.Discover], [QueryKeys.MadeForYouPlaylist]],
    successMessage: 'ListenBrainz updated',
    onSuccess: () => setEditingListenBrainz(false),
  })

  const updateRadio = useMutationPost<UpdateRadioSettingsRequest, void>({
    url: '/api/Settings/UpdateRadioSettings',
    invalidateQueries: [[QueryKeys.AccountSettings], [QueryKeys.Radio]],
  })
  // Shows the choice straight away, while it's saved
  const skipLiveSongs = updateRadio.isPending ? updateRadio.variables.skipLiveSongs : accountSettings?.radioSkipsLiveSongs ?? false

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, styles.pageCompact, settingsStyles.content, padding]}>
      <BackButton />
      <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Settings</Text>

      <SettingsSection title="Account">
        <View style={settingsStyles.account}>
          <AccountBadge username={user?.username ?? ''} size={44} onPress={() => {}} />
          <View style={settingsStyles.accountText}>
            <Text style={settingsStyles.rowLabel}>{user?.username}</Text>
            <Text style={settingsStyles.rowHint}>{user?.isAdmin ? 'Signed in with Navidrome · admin' : 'Signed in with Navidrome'}</Text>
          </View>
          <Button label="Sign out" icon="signOut" onPress={logout} />
        </View>
      </SettingsSection>

      <SettingsSection title="ListenBrainz">
        <SettingRow
          label={listenBrainzUsername === null ? 'Not linked' : `Linked as ${listenBrainzUsername}`}
          hint="Discover shows the playlists ListenBrainz makes for you and the artists you've been playing most"
          inline
        >
          <View style={settingsStyles.options}>
            {listenBrainzUsername !== null && (
              <Button label="Unlink" loading={updateListenBrainz.isPending && !editingListenBrainz} onPress={() => updateListenBrainz.mutate({ username: null })} />
            )}
            <Button label={listenBrainzUsername === null ? 'Link' : 'Change'} onPress={() => setEditingListenBrainz(true)} />
          </View>
        </SettingRow>
        {editingListenBrainz && (
          <TextInputModal
            title="Link ListenBrainz"
            label="ListenBrainz username"
            initialValue={listenBrainzUsername ?? ''}
            confirmLabel="Link"
            loading={updateListenBrainz.isPending}
            onConfirm={(username) => updateListenBrainz.mutate({ username })}
            onClose={() => setEditingListenBrainz(false)}
          />
        )}
      </SettingsSection>

      {(features?.requestsEnabled === true || features?.soulseekStatusEnabled === true || features?.youTubeEnabled === true) && (
        <SettingsSection title="Requests">
          {features.requestsEnabled && (
            <SettingRow
              label="Lidarr"
              hint={[
                "Request albums and artists you don't have",
                requests !== undefined ? allowanceLabel(requests.weeklyLimit, requests.usedThisWeek, requests.nextFreeAt)?.toLowerCase() : undefined,
              ].filter(Boolean).join('. ')}
              inline
            >
              <Button label="Open requests" icon="download" onPress={() => router.push('/requests')} />
            </SettingRow>
          )}
          {features.youTubeEnabled && !features.requestsEnabled && (
            <SettingRow label="YouTube" hint="Paste a YouTube link to save it as audio in the library" inline>
              <Button label="Open requests" icon="download" onPress={() => router.push('/requests')} />
            </SettingRow>
          )}
          {soulseek.status !== undefined && (
            <SettingRow label="Soulseek" hint={soulseekHint(soulseek.status.state)} inline>
              <View style={settingsStyles.options}>
                <StatusPill label={soulseekStateLabel(soulseek.status.state).toUpperCase()} tone={soulseekStateTone(soulseek.status.state)} />
                {canReconnectSoulseek(soulseek.status.state) && (
                  <Button label="Reconnect" icon="refresh" loading={soulseek.reconnecting} onPress={soulseek.reconnect} />
                )}
              </View>
            </SettingRow>
          )}
        </SettingsSection>
      )}
      <SettingsSection title="Your year">
        <SettingRow label="Wrap-up" hint="Your top songs, artists and albums for each year, and when you listened most" inline>
          <Button label="Open" onPress={() => router.push('/wrap-up')} />
        </SettingRow>
      </SettingsSection>

      <SettingsSection title="Radio">
        <SettingRow
          label="Leave out live songs"
          hint="Radio skips live recordings, like “Song (Live)” or songs from “Live at Wembley”. On all your devices"
          inline
        >
          <Switch
            value={skipLiveSongs}
            disabled={accountSettings === undefined}
            onValueChange={(value) => updateRadio.mutate({ skipLiveSongs: value })}
            trackColor={{ false: theme.colours.borderStrong, true: theme.colours.accent }}
            thumbColor={theme.colours.text}
            accessibilityLabel="Leave out live songs on radio"
          />
        </SettingRow>
      </SettingsSection>

      <SettingsSection title="Not for me">
        <SettingRow
          label={notForMe === undefined ? 'Not for me' : notForMeCountLabel(notForMe.items.length)}
          hint="Songs and artists radio, shuffle and Discover leave out"
          inline
        >
          <Button label="Manage" onPress={() => router.push('/not-for-me')} />
        </SettingRow>
      </SettingsSection>

      <SettingsSection title="Appearance">
        <SettingRow label="Theme">
          <View style={settingsStyles.swatches} accessibilityRole="radiogroup" accessibilityLabel="Theme">
            {(Object.keys(themePalettes) as ThemeName[]).map((name) => (
              <ThemeSwatch key={name} name={name} accent={accentName} selected={themeName === name} onPress={() => setThemeName(name)} />
            ))}
          </View>
        </SettingRow>
        <SettingRow label="Accent" hint={accentLabels[accentName]}>
          <View style={settingsStyles.swatches} accessibilityRole="radiogroup" accessibilityLabel="Accent">
            {(Object.keys(accentLabels) as AccentName[]).map((accent) => (
              <AccentSwatch key={accent} accent={accent} themeName={themeName} selected={accentName === accent} onPress={() => setAccentName(accent)} />
            ))}
          </View>
        </SettingRow>
        <SettingRow label="Follow system light and dark" hint="Uses Light when your device is in light mode" inline>
          <Switch
            value={followSystem}
            onValueChange={setFollowSystem}
            trackColor={{ false: theme.colours.borderStrong, true: theme.colours.accent }}
            thumbColor={theme.colours.text}
            accessibilityLabel="Follow system light and dark"
          />
        </SettingRow>
      </SettingsSection>

      <SettingsSection title="Playback on this device">
        <SettingRow label="Streaming quality" hint={qualityDescriptions[quality]}>
          <View style={settingsStyles.options}>
            {qualities.map((option) => (
              <Chip key={option} label={qualityLabels[option]} active={quality === option} onPress={() => setQuality(option)} />
            ))}
          </View>
        </SettingRow>
        <SettingRow label="Even out volume" hint={volumeModeDescriptions[volumeMode]}>
          <View style={settingsStyles.options}>
            {volumeModes.map((mode) => (
              <Chip key={mode} label={mode} active={volumeMode === mode} onPress={() => setVolumeMode(mode)} />
            ))}
          </View>
        </SettingRow>
        <SettingRow label="Cache ahead" hint="Songs coming up in the queue are saved on this device for a while, so a bad connection doesn't stop the music">
          <View style={settingsStyles.options}>
            {preloadOptions.map((count) => (
              <Chip key={count} label={count === 0 ? 'Off' : `${count} songs`} active={preloadCount === count} onPress={() => setPreloadCount(count)} />
            ))}
          </View>
        </SettingRow>
        <SettingRow label="Cached songs" hint="Frees the space; songs are cached again when they're up next. Downloads stay" inline>
          <Button
            label="Clear"
            icon="trash"
            onPress={async () => {
              await cacheManager.clear()
              notificationHelper.success('Cached songs cleared')
            }}
          />
        </SettingRow>
      </SettingsSection>

      {canShowOnDiscord && (
        <SettingsSection title="Discord">
          <SettingRow
            label="Show what's playing"
            hint={discordSettings !== undefined && !discordReady
              ? 'Not set up on this Rabbithole server yet'
              : 'Your Discord profile shows the song, its artist and cover while it plays. Discord needs to be open on this computer'}
            inline
          >
            <Switch
              value={discordPresence && discordReady}
              disabled={!discordReady}
              onValueChange={setDiscordPresence}
              trackColor={{ false: theme.colours.borderStrong, true: theme.colours.accent }}
              thumbColor={theme.colours.text}
              accessibilityLabel="Show what's playing on Discord"
            />
          </SettingRow>
        </SettingsSection>
      )}

      {canShowDesktopUpdates && desktopUpdates.status !== null && (
        <SettingsSection title="Desktop app">
          <DesktopUpdateRow status={desktopUpdates.status} onCheck={desktopUpdates.check} onInstall={desktopUpdates.install} />
        </SettingsSection>
      )}

      {downloadManager.isSupported() && (
        <SettingsSection title="Downloads">
          <SettingRow label="Download quality" hint="For new downloads; songs already downloaded keep theirs">
            <View style={settingsStyles.options}>
              {qualities.map((option) => (
                <Chip key={option} label={qualityLabels[option]} active={downloadQuality === option} onPress={() => void downloadManager.setQuality(option)} />
              ))}
            </View>
          </SettingRow>
          <SettingRow
            label={`${formatBytes(downloads.totalBytes)} used`}
            hint={freeBytes !== undefined && freeBytes !== null ? `${formatBytes(freeBytes)} free on this device` : 'Albums, playlists and liked songs you\'ve downloaded'}
            inline
          >
            <Button label="Remove all" icon="trash" disabled={downloads.collections.length === 0} onPress={() => setRemovingDownloads(true)} />
          </SettingRow>
          <ConfirmModal
            visible={removingDownloads}
            title="Remove all downloads?"
            message="Everything downloaded on this device is deleted. It all stays in your library, it just won't play without a connection."
            confirmLabel="Remove all"
            onConfirm={() => {
              setRemovingDownloads(false)
              void downloadManager.removeAll()
            }}
            onClose={() => setRemovingDownloads(false)}
          />
        </SettingsSection>
      )}

      <SettingsSection title="About">
        <SettingRow label="Privacy policy" hint="What Rabbithole stores and why" inline>
          <Button label="Read" onPress={() => router.push('/privacy')} />
        </SettingRow>
      </SettingsSection>

      <Text style={settingsStyles.version}>{`RABBITHOLE ${Constants.expoConfig?.version ?? ''}`}</Text>
    </ScrollView>
  )
}
