#include "AkSoundEngineDLL.h"

#include <AK/Plugin/AkRoomVerbFXFactory.h>
#include <AK/SoundEngine/Common/AkSoundEngine.h>

namespace
{
	bool g_ready = false;
	AkGameObjectID g_listener = 1;
}

static AkWorldTransform MakeTransform(
	double x, double y, double z,
	float fx, float fy, float fz,
	float tx, float ty, float tz)
{
	AkWorldTransform transform;
	transform.Set(x, y, z, fx, fy, fz, tx, ty, tz);
	return transform;
}

extern "C"
{
	__declspec(dllexport) int Wwise_Init(const wchar_t* bankPath)
	{
		if (g_ready)
			return 0;

		AkMemSettings mem;
		AkStreamMgrSettings stm;
		AkDeviceSettings device;
		AkInitSettings init;
		AkPlatformInitSettings platform;
		AkMusicSettings music;

		AK::MemoryMgr::GetDefaultSettings(mem);
		AK::StreamMgr::GetDefaultSettings(stm);
		AK::StreamMgr::GetDefaultDeviceSettings(device);
		AK::SoundEngine::GetDefaultInitSettings(init);
		AK::SoundEngine::GetDefaultPlatformInitSettings(platform);
		AK::MusicEngine::GetDefaultInitSettings(music);

		AKRESULT result = AK::SOUNDENGINE_DLL::Init(
			&mem, &stm, &device, &init, &platform, &music, nullptr);
		if (result != AK_Success)
			return (int)result;

		if (bankPath != nullptr && bankPath[0] != 0)
		{
			result = AK::SOUNDENGINE_DLL::SetBasePath(bankPath);
			if (result != AK_Success)
			{
				AK::SOUNDENGINE_DLL::Term();
				return (int)result;
			}
		}

		result = AK::SoundEngine::RegisterGameObj(g_listener, "Listener");
		if (result != AK_Success)
		{
			AK::SOUNDENGINE_DLL::Term();
			return (int)result;
		}

		result = AK::SoundEngine::SetDefaultListeners(&g_listener, 1);
		if (result != AK_Success)
		{
			AK::SOUNDENGINE_DLL::Term();
			return (int)result;
		}

		g_ready = true;
		return 0;
	}

	__declspec(dllexport) void Wwise_Term()
	{
		if (!g_ready)
			return;
		AK::SoundEngine::UnregisterGameObj(g_listener);
		AK::SOUNDENGINE_DLL::Term();
		g_ready = false;
	}

	__declspec(dllexport) void Wwise_Tick()
	{
		if (g_ready)
			AK::SOUNDENGINE_DLL::Tick();
	}

	__declspec(dllexport) int Wwise_LoadBank(const char* name)
	{
		if (!g_ready || name == nullptr)
			return (int)AK_Fail;
		AkBankID id = 0;
		return (int)AK::SoundEngine::LoadBank(name, id);
	}

	__declspec(dllexport) int Wwise_Register(unsigned long long id, const char* name)
	{
		if (!g_ready)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::RegisterGameObj(id, name != nullptr ? name : "Emitter");
	}

	__declspec(dllexport) int Wwise_Unregister(unsigned long long id)
	{
		if (!g_ready)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::UnregisterGameObj(id);
	}

	__declspec(dllexport) int Wwise_SetPosition(
		unsigned long long id,
		double x, double y, double z,
		float fx, float fy, float fz,
		float tx, float ty, float tz)
	{
		if (!g_ready)
			return (int)AK_Fail;
		AkWorldTransform transform = MakeTransform(x, y, z, fx, fy, fz, tx, ty, tz);
		return (int)AK::SoundEngine::SetPosition(id, transform);
	}

	__declspec(dllexport) int Wwise_SetTwoOpenings(
		unsigned long long id,
		double ax, double ay, double az,
		double bx, double by, double bz)
	{
		if (!g_ready)
			return (int)AK_Fail;
		AkSoundPosition openings[2];
		openings[0].Set(ax, ay, az, 0.f, 0.f, 1.f, 0.f, 1.f, 0.f);
		openings[1].Set(bx, by, bz, 0.f, 0.f, 1.f, 0.f, 1.f, 0.f);
		return (int)AK::SoundEngine::SetMultiplePositions(
			id,
			openings,
			2,
			AK::SoundEngine::MultiPositionType_MultiDirections);
	}

	__declspec(dllexport) int Wwise_Suspend()
	{
		if (!g_ready)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::Suspend(false, true);
	}

	__declspec(dllexport) int Wwise_Wake()
	{
		if (!g_ready)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::WakeupFromSuspend(0);
	}

	__declspec(dllexport) int Wwise_PostEvent(const char* name, unsigned long long id)
	{
		if (!g_ready || name == nullptr)
			return 0;
		return (int)AK::SoundEngine::PostEvent(name, id);
	}

	__declspec(dllexport) int Wwise_SetState(const char* group, const char* state)
	{
		if (!g_ready || group == nullptr || state == nullptr)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::SetState(group, state);
	}

	__declspec(dllexport) int Wwise_SetSwitch(const char* group, const char* value, unsigned long long id)
	{
		if (!g_ready || group == nullptr || value == nullptr)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::SetSwitch(group, value, id);
	}

	__declspec(dllexport) int Wwise_SetRTPC(const char* name, float value)
	{
		if (!g_ready || name == nullptr)
			return (int)AK_Fail;
		return (int)AK::SoundEngine::SetRTPCValue(name, (AkRtpcValue)value, AK_INVALID_GAME_OBJECT);
	}
}
