import logging
from datetime import timedelta

from homeassistant.components.media_player.const import MediaPlayerState
from homeassistant.helpers.update_coordinator import (
    DataUpdateCoordinator,
    UpdateFailed,
)

_LOGGER = logging.getLogger(__name__)


def _map_state(api_state: str) -> MediaPlayerState:
    """Map API state to Home Assistant MediaPlayerState."""
    return {
        "Play": MediaPlayerState.PLAYING,
        "Buffering": MediaPlayerState.PAUSED,
        "Pause": MediaPlayerState.PAUSED,
        "Stopped": MediaPlayerState.IDLE,
    }.get(api_state, MediaPlayerState.IDLE)


class RadioCoordinator(DataUpdateCoordinator):
    def __init__(self, hass, api, session):
        super().__init__(
            hass=hass,
            logger=_LOGGER,
            name="radio_stream",
            update_interval=timedelta(seconds=2),
        )
        self.api = api
        self.session = session

    async def _async_update_data(self):
        try:
            api_state = await self.api.get_state(self.session)

            return {
                "state": _map_state(api_state),
                "volume": await self.api.get_volume(self.session),
                "media_url": await self.api.get_media_url(self.session),
            }

        except Exception as err:
            _LOGGER.error("Failed to update radio state: %s", err)
            raise UpdateFailed(str(err)) from err
