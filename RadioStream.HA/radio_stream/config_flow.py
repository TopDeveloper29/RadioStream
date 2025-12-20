import voluptuous as vol
from homeassistant import config_entries
from homeassistant.config_entries import ConfigFlow, OptionsFlow
from .const import DOMAIN, CONF_API_URL, CONF_STREAM_URL


class RadioStreamConfigFlow(ConfigFlow, domain=DOMAIN):
    VERSION = 1

    async def async_step_user(self, user_input=None):
        if user_input is not None:
            return self.async_create_entry(
                title="Radio Player",
                data=user_input,
            )

        # Show the form to get initial config data
        return self.async_show_form(
            step_id="user",
            data_schema=vol.Schema(
                {
                    vol.Required(CONF_API_URL): str,
                    vol.Required(CONF_STREAM_URL): str,
                }
            ),
        )

    @staticmethod
    def async_get_options_flow(config_entry):
        """Return the options flow handler."""
        return RadioStreamOptionsFlow(config_entry)


class RadioStreamOptionsFlow(OptionsFlow):
    def __init__(self, config_entry):
        """Initialize options flow."""
        self.config_entry = config_entry

    async def async_step_init(self, user_input=None):
        """Manage the options."""
        if user_input is not None:
            # Create options entry with updated user input
            return self.async_create_entry(data=user_input)

        # Suggest defaults and show the form
        schema = vol.Schema(
            {
                vol.Required(
                    CONF_STREAM_URL,
                    default=self.config_entry.options.get(
                        CONF_STREAM_URL,
                        self.config_entry.data.get(CONF_STREAM_URL),
                    ),
                ): str,
            }
        )

        # Add suggested values to schema so UI pre-fills fields
        schema = self.add_suggested_values_to_schema(schema, self.config_entry.options)

        return self.async_show_form(
            step_id="init",
            data_schema=schema,
        )
