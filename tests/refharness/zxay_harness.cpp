// zxtune (modizer libs/libzxtune) 기준 프로그램: PT2 · STC · ASC · SQT 재생기의 프레임마다 AY 레지스터.
// 원본 소스는 그대로 — 형식마다 *_supp.cpp를 이 파일에 넣어 그 Factory를 바로 쓴다 (플러그인 등록 틀은 쓰지 않음).
// 쓰기: zxayref 형식(pt2|stc|asc|sqt) 곡 출력.txt 프레임수
//  - 프레임마다 "f 마스크 r0 … r13" (16진, 마스크 = 이 프레임에 쓴 레지스터 비트 — 안 쓴 레지스터는 앞 값)
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <vector>
#include "core/plugins/players/ay/pt2_supp.cpp"
#include "core/plugins/players/ay/asc_supp.cpp"
#include "core/plugins/players/ay/sqt_supp.cpp"
#include "core/plugins/players/ay/soundtracker.h"
#include <formats/chiptune/aym/soundtracker.h>
#include <binary/container_factories.h>
#include <parameters/container.h>

int main(int argc, char **argv)
{
	if (argc < 5) { std::fprintf(stderr, "zxayref pt2|stc|asc|sqt song out.txt frames\n"); return 2; }
	FILE *f = std::fopen(argv[2], "rb");
	if (!f) return 1;
	std::fseek(f, 0, SEEK_END); long n = std::ftell(f); std::fseek(f, 0, SEEK_SET);
	std::vector<uint8_t> buf(n);
	std::fread(&buf[0], 1, n, f); std::fclose(f);
	const Binary::Container::Ptr data = Binary::CreateContainer(&buf[0], buf.size());
	Module::AYM::Factory::Ptr factory;
	std::string kind = argv[1];
	if (kind == "pt2") factory = boost::make_shared<Module::ProTracker2::Factory>();
	else if (kind == "asc") factory = boost::make_shared<Module::ASCSoundMaster::Factory>(Formats::Chiptune::ASCSoundMaster::Ver1::CreateDecoder());
	else if (kind == "sqt") factory = boost::make_shared<Module::SQTracker::Factory>();
	else if (kind == "stc") factory = Module::SoundTracker::CreateModulesFactory(Formats::Chiptune::SoundTracker::Ver1::CreateCompiledDecoder());
	Module::PropertiesBuilder props;
	const Module::AYM::Chiptune::Ptr tune = factory->CreateChiptune(props, *data);
	if (!tune) { std::fprintf(stderr, "parse failed\n"); return 1; }
	const Parameters::Accessor::Ptr params = tune->GetProperties();
	const Module::AYM::TrackParameters::Ptr track = Module::AYM::TrackParameters::Create(params);
	const Module::AYM::DataIterator::Ptr it = tune->CreateDataIterator(track);
	FILE *o = std::fopen(argv[3], "wb");
	int frames = std::atoi(argv[4]);
	std::printf("frames %u loop %u\n", tune->GetInformation()->FramesCount(), tune->GetInformation()->LoopFrame());
	for (int fr = 0; fr < frames && it->IsValid(); fr++)
	{
		Devices::AYM::Registers r = it->GetData();
		uint_t mask = 0;
		std::fprintf(o, "%d", fr);
		for (uint_t i = 0; i < 14; i++) if (r.Has(static_cast<Devices::AYM::Registers::Index>(i))) mask |= 1u << i;
		std::fprintf(o, " %04x", mask);
		for (uint_t i = 0; i < 14; i++) std::fprintf(o, " %02x", r.Has(static_cast<Devices::AYM::Registers::Index>(i)) ? r[static_cast<Devices::AYM::Registers::Index>(i)] : 0);
		std::fprintf(o, "\n");
		it->NextFrame(true);   // 되돌아가며 이어서 (재생처럼)
	}
	std::fclose(o);
	return 0;
}

// 플러그인 등록 (*_supp.cpp의 Register…Support)은 쓰지 않음 — 링크용 자리
namespace ZXTune
{
	PlayerPlugin::Ptr CreatePlayerPlugin(const String&, Formats::Chiptune::Decoder::Ptr, Module::AYM::Factory::Ptr) { return PlayerPlugin::Ptr(); }
}
