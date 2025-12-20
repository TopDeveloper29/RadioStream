import voluptuous as vol

from homeassistant.config_entries import ConfigFlow, OptionsFlow
from homeassistant.helpers import config_validation as cv

from .const import DOMAIN, CONF_API_URL, CONF_STREAM_URL


class RadioStreamConfigFlow(ConfigFlow, domain=DOMAIN):
    VERSION = 1

    async def async_step_user(self, user_input=None):
        errors = {}

        if user_input is not None:
            try:
                cv.url(user_input[CONF_API_URL])
                cv.url(user_input[CONF_STREAM_URL])
            except vol.Invalid:
                errors["base"] = "Please provide valid urls"
            else:
                return self.async_create_entry(
                    title="Radio Player",
                    data=user_input,
                )

        return self.async_show_form(
            step_id="user",
            data_schema=vol.Schema(
                {
                    vol.Required(CONF_API_URL): str,
                    vol.Required(CONF_STREAM_URL): str,
                }
            ),
            errors=errors,
        )

    @classmethod
    def async_get_options_flow(cls, config_entry):
        return RadioStreamOptionsFlow()


class RadioStreamOptionsFlow(OptionsFlow):
    async def async_step_init(self, user_input=None):
        errors = {}

        if user_input is not None:
            try:
                cv.url(user_input[CONF_STREAM_URL])
            except vol.Invalid:
                errors["base"] = "Please provide a valid media url"
            else:
                return self.async_create_entry(title="", data=user_input)

        return self.async_show_form(
            step_id="init",
            data_schema=vol.Schema(
                {
                    vol.Required(
                        CONF_STREAM_URL,
                        default=self.config_entry.options.get(
                            CONF_STREAM_URL,
                            self.config_entry.data.get(CONF_STREAM_URL),
                        ),
                    ): str,
                }
            ),
            errors=errors,
        )
