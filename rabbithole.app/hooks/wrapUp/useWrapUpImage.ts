import { isUnreachableError } from '@/helpers/api/apiClient'
import { wrapUpImageUrl } from '@/helpers/api/mediaUrls'
import { imageSaver } from '@/helpers/images'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { wrapUpImageFileName } from '@/helpers/ui/wrapUpHelper'
import { useState } from 'react'

/** Downloads (web, desktop) or shares (Android) the year's share image, which the API draws */
export const useWrapUpImage = (year: number, timeZone: string) => {
  const [saving, setSaving] = useState(false)

  const save = async () => {
    setSaving(true)

    try {
      await imageSaver.save(wrapUpImageUrl(year, timeZone), wrapUpImageFileName(year))
    } catch (error) {
      // The API client has already said it can't reach Rabbithole
      if (!isUnreachableError(error)) {
        notificationHelper.error('Couldn\'t make your wrap-up image')
      }
    } finally {
      setSaving(false)
    }
  }

  return { save, saving, label: imageSaver.actionLabel }
}
