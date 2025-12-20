# RadioStream
It allow you to stream audio from a url (like online radio stream)
## Client
Provide a user friendly UI to control the server.

<img width="507" height="275" alt="Client" src="https://github.com/user-attachments/assets/9ab4fd74-3788-485d-9b39-7c7c6f8ea699" />

## Server
It stream the audio from the url that you configure using the api (/SetMediaUrl) and expose some api method to control the server remotly
| Full Path | Short Path | Description |
|-----------|-----|----------------------------------------------------|
| /SetMediaUrl | /smu | Configure the media url to stream |
| /GetMediaUrl | /gmu | Get the current media url configure on server |
| /PlayPause | /pp | Base on current state play or pause the media player |
| /Sync | /s | Get lastest stream from url (usefull if media player was previously pause) |
| /GetState | /gs | Get the current state of the media player (Play, Pause, Stop, Buffering) |
| /GetVolume | /gv | Get the current volume of the media player |
| /SetVolume | /sv | Set the current volume of the media player |

<img width="812" height="162" alt="Server" src="https://github.com/user-attachments/assets/485835f2-d08c-4ae6-9dd1-8343e7861ecb" />

## Home assistant
It allow you to integrate RadioStream.Server to Home Assistant

[How to setup](https://github.com/TopDeveloper29/RadioStream/tree/master/RadioStream.HA)

<img width="723" height="713" alt="image" src="https://github.com/user-attachments/assets/29ec74ff-07b0-4358-9b9d-978cd51abfd2" />

