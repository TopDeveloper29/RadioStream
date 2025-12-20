from homeassistant.helpers.aiohttp_client import async_get_clientsession

from .api import RadioApiClient
from .coordinator import RadioCoordinator
from .const import (
    DOMAIN,
    PLATFORMS,
    CONF_API_URL,
    CONF_STREAM_URL,
)


async def async_setup_entry(hass, entry):
    session = async_get_clientsession(hass)

    api = RadioApiClient(entry.data[CONF_API_URL])

    # Stream URL : options > config initiale
    stream_url = entry.options.get(
        CONF_STREAM_URL,
        entry.data[CONF_STREAM_URL],
    )

    # Configure le device
    await api.set_media_url(session, stream_url)
 
    coordinator = RadioCoordinator(hass, api, session)
    await coordinator.async_config_entry_first_refresh()

    hass.data.setdefault(DOMAIN, {})[entry.entry_id] = coordinator

    await hass.config_entries.async_forward_entry_setups(
        entry, PLATFORMS
    )

    return True


async def async_unload_entry(hass, entry):
    return await hass.config_entries.async_unload_platforms(
        entry, PLATFORMS
    )
