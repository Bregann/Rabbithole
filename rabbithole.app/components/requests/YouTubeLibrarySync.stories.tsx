import type { Meta, StoryObj } from '@storybook/react-native-web-vite'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { GetYouTubeDownloadsDto, YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { expect, waitFor } from 'storybook/test'
import YouTubeLibrarySync from './YouTubeLibrarySync'

const downloading: YouTubeDownloadItem = {
  id: 1,
  url: 'https://www.youtube.com/watch?v=harbour-session',
  title: 'Harbour Lights (Acoustic Session)',
  channel: 'The Lowlands',
  thumbnailUrl: null,
  itemCount: 1,
  status: 'Downloading',
  progress: 1,
  message: null,
  requestedAt: '2026-12-22T11:00:00Z',
  finishedAt: null,
}

const listOf = (download: YouTubeDownloadItem): GetYouTubeDownloadsDto => ({ enabled: true, downloads: [download] })

// Its own client, already holding a download and Home, so nothing is fetched
const queryClient = new QueryClient({ defaultOptions: { queries: { staleTime: Infinity, retry: false } } })

const meta = {
  component: YouTubeLibrarySync,
  decorators: [(Story) => <QueryClientProvider client={queryClient}><Story /></QueryClientProvider>],
  beforeEach: () => {
    queryClient.clear()
    queryClient.setQueryData([QueryKeys.Home], {})
    queryClient.setQueryData([QueryKeys.YouTubeDownloads], listOf(downloading))
  },
} satisfies Meta<typeof YouTubeLibrarySync>

export default meta
type Story = StoryObj<typeof meta>

const homeIsOutOfDate = () => queryClient.getQueryState([QueryKeys.Home])?.isInvalidated

/** It draws nothing; Home is loaded again once the download has been saved and is in the library */
export const ReloadsHomeWhenSaved: Story = {
  play: async ({ canvas }) => {
    await expect(canvas.queryByText(/./)).toBeNull()
    await expect(homeIsOutOfDate()).toBe(false)

    queryClient.setQueryData([QueryKeys.YouTubeDownloads], listOf({ ...downloading, status: 'Done' }))
    await waitFor(() => expect(homeIsOutOfDate()).toBe(true))
  },
}

export const LeavesHomeWhenItFailed: Story = {
  play: async () => {
    queryClient.setQueryData([QueryKeys.YouTubeDownloads], listOf({ ...downloading, status: 'Failed' }))
    await new Promise((resolve) => setTimeout(resolve, 200))
    await expect(homeIsOutOfDate()).toBe(false)
  },
}
