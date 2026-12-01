/////////////////////////////////////////////////////////////////////////////////////////////////////
//
// Audiokinetic Wwise generated include file. Do not edit.
//
/////////////////////////////////////////////////////////////////////////////////////////////////////

#ifndef __WWISE_IDS_H__
#define __WWISE_IDS_H__

#include <AK/SoundEngine/Common/AkTypes.h>

namespace AK
{
    namespace EVENTS
    {
        static const AkUniqueID PLAY_BLD_AMB_ENCFOREST_TIME = 944363177U;
        static const AkUniqueID PLAY_EATSFX = 92406833U;
        static const AkUniqueID PLAY_MS_GAMEPLAY = 2585308549U;
        static const AkUniqueID PLAY_RND_ENEMYDEATH = 1853332835U;
        static const AkUniqueID PLAY_RND_JUMP = 2655222125U;
        static const AkUniqueID PLAY_SFX_CAVE_MAGICAL_LOOP = 490756411U;
        static const AkUniqueID PLAY_SWC_FOOTSTEPS = 1768203275U;
        static const AkUniqueID PLAY_SWC_HIT = 1834112345U;
    } // namespace EVENTS

    namespace STATES
    {
        namespace SG_GAMEPLAY
        {
            static const AkUniqueID GROUP = 622656662U;

            namespace STATE
            {
                static const AkUniqueID COMBAT = 2764240573U;
                static const AkUniqueID EXPLORING = 1823678183U;
                static const AkUniqueID MENU = 2607556080U;
                static const AkUniqueID NONE = 748895195U;
            } // namespace STATE
        } // namespace SG_GAMEPLAY

        namespace SG_PLAYER
        {
            static const AkUniqueID GROUP = 2804678473U;

            namespace STATE
            {
                static const AkUniqueID ALIVE = 655265632U;
                static const AkUniqueID DEAD = 2044049779U;
                static const AkUniqueID NONE = 748895195U;
            } // namespace STATE
        } // namespace SG_PLAYER

        namespace STATESET
        {
            static const AkUniqueID GROUP = 750250976U;

            namespace STATE
            {
                static const AkUniqueID CAVE = 4122393694U;
                static const AkUniqueID FOREST = 491961918U;
                static const AkUniqueID HUT = 646625300U;
                static const AkUniqueID NONE = 748895195U;
                static const AkUniqueID SNOWFOREST = 3814365175U;
                static const AkUniqueID SWAMPFOREST = 1315121224U;
            } // namespace STATE
        } // namespace STATESET

    } // namespace STATES

    namespace SWITCHES
    {
        namespace FOOTSTEPS
        {
            static const AkUniqueID GROUP = 2385628198U;

            namespace SWITCH
            {
                static const AkUniqueID DIRT = 2195636714U;
                static const AkUniqueID GRASS = 4248645337U;
                static const AkUniqueID GRAVEL = 2185786256U;
                static const AkUniqueID ROCK = 2144363834U;
                static const AkUniqueID WATER = 2654748154U;
            } // namespace SWITCH
        } // namespace FOOTSTEPS

        namespace HIT
        {
            static const AkUniqueID GROUP = 1116398592U;

            namespace SWITCH
            {
                static const AkUniqueID ONEHIT = 1850445558U;
                static const AkUniqueID THREEHIT = 1511018886U;
                static const AkUniqueID TWOHIT = 3681276200U;
            } // namespace SWITCH
        } // namespace HIT

    } // namespace SWITCHES

    namespace GAME_PARAMETERS
    {
        static const AkUniqueID SS_AIR_FEAR = 1351367891U;
        static const AkUniqueID SS_AIR_FREEFALL = 3002758120U;
        static const AkUniqueID SS_AIR_FURY = 1029930033U;
        static const AkUniqueID SS_AIR_MONTH = 2648548617U;
        static const AkUniqueID SS_AIR_PRESENCE = 3847924954U;
        static const AkUniqueID SS_AIR_RPM = 822163944U;
        static const AkUniqueID SS_AIR_SIZE = 3074696722U;
        static const AkUniqueID SS_AIR_STORM = 3715662592U;
        static const AkUniqueID SS_AIR_TIMEOFDAY = 3203397129U;
        static const AkUniqueID SS_AIR_TURBULENCE = 4160247818U;
        static const AkUniqueID TIME = 2654366170U;
        static const AkUniqueID VOLUME_AMBIENCE = 269715282U;
        static const AkUniqueID VOLUME_MUSIC = 3891337659U;
        static const AkUniqueID VOLUME_SFX = 3673881719U;
    } // namespace GAME_PARAMETERS

    namespace BANKS
    {
        static const AkUniqueID INIT = 1355168291U;
        static const AkUniqueID MAIN = 3161908922U;
    } // namespace BANKS

    namespace BUSSES
    {
        static const AkUniqueID AMBIENCE = 85412153U;
        static const AkUniqueID MASTER_AUDIO_BUS = 3803692087U;
        static const AkUniqueID MUSIC = 3991942870U;
        static const AkUniqueID REVERBS = 3545700988U;
        static const AkUniqueID SFX = 393239870U;
    } // namespace BUSSES

    namespace AUX_BUSSES
    {
        static const AkUniqueID RVB1 = 2425890738U;
    } // namespace AUX_BUSSES

    namespace AUDIO_DEVICES
    {
        static const AkUniqueID NO_OUTPUT = 2317455096U;
        static const AkUniqueID SYSTEM = 3859886410U;
    } // namespace AUDIO_DEVICES

}// namespace AK

#endif // __WWISE_IDS_H__
