// zxtune AY (ZXAYEMUL, Z80 + AY + 비퍼) 기준 프로그램: ay_supp.cpp를 그대로 넣고 그 ModuleData · Computer · PortsPlexer를 쓴다.
// 포트 쓰기를 가로채 "틱 포트 값" (Z80 클럭 = 3.5MHz, 명령 시작 시각)으로 적고, 프레임마다 "f 번호" (프레임 = 20ms = 70000틱: Interrupt → Execute).
// 쓰기: zxayemul 곡.ay 출력.txt 프레임수 [곡번호]
#include <cstdio>
#include <cstdlib>
#include <vector>
#include "core/plugins/players/ay/ay_supp.cpp"
#include <binary/container_factories.h>
#include <parameters/container.h>

namespace
{
	FILE *Out = 0;

	class StubAym : public Devices::AYM::Device
	{
	public:
		virtual void RenderData(const Devices::AYM::DataChunk&) {}
		virtual void RenderData(const std::vector<Devices::AYM::DataChunk>&) {}
		virtual void Reset() {}
	};

	class LoggingPorts : public Devices::Z80::ChipIO
	{
	public:
		explicit LoggingPorts(Module::AY::PortsPlexer::Ptr d) : Delegate(d) {}
		virtual uint8_t Read(uint16_t port)
		{
			const uint8_t v = Delegate->Read(port);
			return v;
		}
		virtual void Write(const Devices::Z80::Oscillator& t, uint16_t port, uint8_t data)
		{
			if (Out) std::fprintf(Out, "%llu %04x %02x\n", (unsigned long long)t.GetCurrentTick(), port, data);
			Delegate->Write(t, port, data);
		}
	private:
		const Module::AY::PortsPlexer::Ptr Delegate;
	};
}

namespace ZXTune
{
	PlayerPlugin::Ptr CreatePlayerPlugin(const String&, uint_t, Formats::Chiptune::Decoder::Ptr, Module::Factory::Ptr) { return PlayerPlugin::Ptr(); }
}

int main(int argc, char** argv)
{
	if (argc < 4) { std::fprintf(stderr, "zxayemul song.ay out.txt frames [song]\n"); return 2; }
	FILE* f = std::fopen(argv[1], "rb");
	if (!f) return 1;
	std::fseek(f, 0, SEEK_END); long n = std::ftell(f); std::fseek(f, 0, SEEK_SET);
	std::vector<uint8_t> buf(n);
	std::fread(&buf[0], 1, n, f); std::fclose(f);
	const int song = argc > 4 ? std::atoi(argv[4]) : 0;
	const Binary::Container::Ptr data = Binary::CreateContainer(&buf[0], buf.size());
	Module::PropertiesBuilder props;
	Module::AY::DataBuilder builder(props, 3 * 60 * 50);
	if (!Formats::Chiptune::AY::Parse(*data, song, builder)) { std::fprintf(stderr, "parse failed\n"); return 1; }
	const Module::AY::ModuleData::Ptr md = builder.GetResult();
	const Parameters::Accessor::Ptr params = Parameters::Container::Create();
	const Devices::Z80::ChipParameters::Ptr cpuParams = boost::make_shared<Module::AY::CPUParameters>(params);
	const Module::AY::DataChannel::Ptr channel = Module::AY::DataChannel::Create(boost::make_shared<StubAym>(), boost::make_shared<Module::AY::StubBeeper>());
	const Module::AY::PortsPlexer::Ptr plexer = Module::AY::PortsPlexer::Create(channel);
	const boost::shared_ptr<LoggingPorts> ports = boost::make_shared<LoggingPorts>(plexer);
	const Devices::Z80::Chip::Ptr cpu = md->CreateCPU(cpuParams, ports);
	Out = std::fopen(argv[2], "wb");
	std::printf("frames %u\n", md->Frames);
	const int frames = std::atoi(argv[3]);
	const bool dbg = std::getenv("ZXAY_DEBUG") != 0;   // 프레임마다 인터럽트 창 뒤 · 끝 틱 ("i" · "e")
	Devices::Z80::Stamp last;
	const Devices::Z80::Stamp step = Time::Microseconds(20000);
	for (int fr = 0; fr < frames; fr++)
	{
		std::fprintf(Out, "f %d\n", fr);
		last += step;
		cpu->Interrupt();
		if (dbg) std::fprintf(Out, "i %llu\n", (unsigned long long)cpu->GetTick());
		cpu->Execute(last);
		if (dbg) std::fprintf(Out, "e %llu\n", (unsigned long long)cpu->GetTick());
		channel->RenderFrame(last);
	}
	std::fclose(Out);
	return 0;
}

// 소리 칩 · 분석기 (재생 틀에서만 부름 — 여기서는 쓰지 않음) · modizer 화면용 전역: 링크용 자리
namespace Devices { namespace Beeper { Chip::Ptr CreateChip(ChipParameters::Ptr, Sound::Receiver::Ptr) { return Chip::Ptr(); } } }
namespace Module { namespace AYM {
	Devices::AYM::Chip::Ptr CreateChip(Parameters::Accessor::Ptr, Sound::Receiver::Ptr) { return Devices::AYM::Chip::Ptr(); }
	Analyzer::Ptr CreateAnalyzer(Devices::AYM::Device::Ptr) { return Analyzer::Ptr(); }
} }
char m_voice_current_total;
int m_voicesForceOfs;
unsigned int vgm_last_note[SOUND_MAXVOICES_BUFFER_FX];
unsigned int vgm_last_vol[SOUND_MAXVOICES_BUFFER_FX];
