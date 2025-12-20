from homeassistant.components.media_player import (
    MediaPlayerEntity,
    MediaPlayerEntityFeature,
)
from homeassistant.components.media_player.const import MediaPlayerState
from homeassistant.helpers.update_coordinator import CoordinatorEntity

from .const import DOMAIN


async def async_setup_entry(hass, entry, async_add_entities):
    coordinator = hass.data[DOMAIN][entry.entry_id]
    async_add_entities([RadioMediaPlayer(coordinator, entry.entry_id)])


class RadioMediaPlayer(CoordinatorEntity, MediaPlayerEntity):
    _attr_name = "Radio Player"
    _attr_icon = "mdi:radio"

    _attr_supported_features = (
        MediaPlayerEntityFeature.PLAY
        | MediaPlayerEntityFeature.PAUSE
        | MediaPlayerEntityFeature.VOLUME_SET
        | MediaPlayerEntityFeature.NEXT_TRACK
    )

    def __init__(self, coordinator, entry_id):
        super().__init__(coordinator)
        self._attr_unique_id = f"{entry_id}_radio_player"

        # Media artwork (dynamic media image is acceptable)
        self.media_image_url = "https://hbdv.org/radio_stream.png"

    @property
    def state(self):
        return self.coordinator.data["state"]

    @property
    def volume_level(self):
        return self.coordinator.data["volume"] / 100

    async def async_set_volume_level(self, volume):
        await self.coordinator.api.set_volume(
            self.coordinator.session,
            int(volume * 100),
        )
        await self.coordinator.async_request_refresh()

    async def async_media_play(self):
        if self.state != MediaPlayerState.PLAYING:
            await self.coordinator.api.play_pause(self.coordinator.session)
            await self.coordinator.async_request_refresh()

    async def async_media_pause(self):
        if self.state == MediaPlayerState.PLAYING:
            await self.coordinator.api.play_pause(self.coordinator.session)
            await self.coordinator.async_request_refresh()

    async def async_media_next_track(self):
        await self.coordinator.api.sync(self.coordinator.session)
        await self.coordinator.async_request_refresh()

    @property
    def device_info(self):
        return {
            "identifiers": {(DOMAIN, "radio_device")},
            "name": "Radio Device",
            "manufacturer": "Custom",
            "model": "API Radio",
        }
