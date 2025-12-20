import aiohttp

class RadioApiClient:
    def __init__(self, api_url):
        self._api_url = api_url.rstrip("/")

    async def _get(self, session, path):
        async with session.get(f"{self._api_url}{path}") as resp:
            resp.raise_for_status()
            return await resp.text()

    async def set_media_url(self, session, url):
        return await self._get(session, f'/SetMediaUrl?url={url}')

    async def get_media_url(self, session):
        return await self._get(session, "/GetMediaUrl")

    async def set_volume(self, session, percent):
        return await self._get(session, f"/SetVolume?percent={percent}")

    async def get_volume(self, session):
        value = await self._get(session, "/GetVolume")
        try:
            return int(round(float(value)))
        except ValueError:
            return 0


    async def play_pause(self, session):
        return await self._get(session, "/PlayPause")

    async def get_state(self, session):
        return await self._get(session, "/GetState")

    async def sync(self, session):
        return await self._get(session, "/Sync")
