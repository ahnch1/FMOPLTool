// 이 파일은 MAME src/devices/cpu/h8/h8.lst (license:BSD-3-Clause, copyright-holders:Olivier Galibert)에서 genh8.py로 만든 것 — 손으로 고치지 말 것.
// H8/300H (type h) 명령만. 사이클 세기는 MAME와 같다 (접근 2 · 내부 n+1).
#pragma warning disable IDE1006, CS0162, CS0675
namespace AdlibComposer.Audio.Cpu;

public sealed partial class H8300H
{
	// nop - -
	private void op_0_nop()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.l r32ih r32l
	private void op_1_mov_l_r32ih_r32l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		m_TMP1 = (uint)(read16(m_TMP2) << (int)(16));
		m_TMP1 = (uint)(m_TMP1 | (read16(m_TMP2+2)));
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		prefetch_done();
		}
	}

	// mov.l r32l r32ih
	private void op_2_mov_l_r32l_r32ih()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		m_TMP1 = (uint)(r32_r(m_IR[1]));
		set_nzv32(m_TMP1);
		write16(m_TMP2, m_TMP1 >> (int)(16));
		write16(m_TMP2+2, m_TMP1);
		prefetch_done();
		}
	}

	// mov.l abs16 r32l
	private void op_3_mov_l_abs16_r32l()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(s16(m_IR[2]));
		m_TMP1 = (uint)(read16(m_TMP2) << (int)(16));
		m_TMP1 = (uint)(m_TMP1 | (read16(m_TMP2+2)));
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		prefetch_done();
		}
	}

	// mov.l abs32 r32l
	private void op_4_mov_l_abs32_r32l()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)((m_IR[2] << (int)(16)) | m_IR[3]);
		m_TMP1 = (uint)(read16(m_TMP2) << (int)(16));
		m_TMP1 = (uint)(m_TMP1 | (read16(m_TMP2+2)));
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		prefetch_done();
		}
	}

	// mov.l r32l abs16
	private void op_5_mov_l_r32l_abs16()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1]));
		m_TMP2 = (uint)(s16(m_IR[2]));
		set_nzv32(m_TMP1);
		write16(m_TMP2, m_TMP1 >> (int)(16));
		write16(m_TMP2+2, m_TMP1);
		prefetch_done();
		}
	}

	// mov.l r32l abs32
	private void op_6_mov_l_r32l_abs32()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1]));
		m_TMP2 = (uint)((m_IR[2] << (int)(16)) | m_IR[3]);
		set_nzv32(m_TMP1);
		write16(m_TMP2, m_TMP1 >> (int)(16));
		write16(m_TMP2+2, m_TMP1);
		prefetch_done();
		}
	}

	// mov.l r32ph r32l
	private void op_7_mov_l_r32ph_r32l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP2 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		m_TMP1 = (uint)(read16(m_TMP2) << (int)(16));
		m_TMP1 = (uint)(m_TMP1 | (read16(m_TMP2+2)));
		m_TMP2 = (uint)(m_TMP2 + (4));
		r32_w(m_IR[1] >> (int)(4), m_TMP2);
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		prefetch_done();
		}
	}

	// mov.l r32l pr32h
	private void op_8_mov_l_r32l_pr32h()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP1 = (uint)(r32_r(m_IR[1]));
		m_TMP2 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		m_TMP2 = (uint)(m_TMP2 - (4));
		r32_w(m_IR[1] >> (int)(4), m_TMP2);
		set_nzv32(m_TMP1);
		write16(m_TMP2, m_TMP1 >> (int)(16));
		write16(m_TMP2+2, m_TMP1);
		prefetch_done();
		}
	}

	// mov.l r32d16h r32l
	private void op_9_mov_l_r32d16h_r32l()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + s16(m_IR[2]));
		m_TMP2 = (uint)(read16(m_TMP1) << (int)(16));
		m_TMP2 = (uint)(m_TMP2 | (read16(m_TMP1+2)));
		set_nzv32(m_TMP2);
		r32_w(m_IR[1], m_TMP2);
		prefetch_done();
		}
	}

	// mov.l r32l r32d16h
	private void op_10_mov_l_r32l_r32d16h()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + s16(m_IR[2]));
		m_TMP2 = (uint)(r32_r(m_IR[1]));
		set_nzv32(m_TMP2);
		write16(m_TMP1, m_TMP2 >> (int)(16));
		write16(m_TMP1+2, m_TMP2);
		prefetch_done();
		}
	}

	// mov.l r32d32hh r32l
	private void op_11_mov_l_r32d32hh_r32l()
	{
		unchecked {
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[4] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + (m_IR[3] << (int)(16)) + m_IR[4]);
		m_TMP2 = (uint)(read16(m_TMP1) << (int)(16));
		m_TMP2 = (uint)(m_TMP2 | (read16(m_TMP1+2)));
		set_nzv32(m_TMP2);
		r32_w(m_IR[2], m_TMP2);
		prefetch_done();
		}
	}

	// mov.l r32l r32d32hh
	private void op_12_mov_l_r32l_r32d32hh()
	{
		unchecked {
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[4] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + (m_IR[3] << (int)(16)) + m_IR[4]);
		m_TMP2 = (uint)(r32_r(m_IR[2]));
		set_nzv32(m_TMP2);
		write16(m_TMP1, m_TMP2 >> (int)(16));
		write16(m_TMP1+2, m_TMP2);
		prefetch_done();
		}
	}

	// ldc.w r32ih ccr
	private void op_13_ldc_w_r32ih_ccr()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		m_CCR = (uint)(read16(m_TMP1) >> (int)(8));
		update_irq_filter();
		prefetch_done_noirq();
		}
	}

	// stc.w ccr r32ih
	private void op_14_stc_w_ccr_r32ih()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		write16(m_TMP1, (m_CCR << (int)(8)) | m_CCR);
		prefetch_done();
		}
	}

	// ldc.w abs16 ccr
	private void op_15_ldc_w_abs16_ccr()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(s16(m_IR[2]));
		m_CCR = (uint)(read16(m_TMP1) >> (int)(8));
		update_irq_filter();
		prefetch_done_noirq();
		}
	}

	// ldc.w abs32 ccr
	private void op_16_ldc_w_abs32_ccr()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)((m_IR[2] << (int)(16)) | m_IR[3]);
		m_CCR = (uint)(read16(m_TMP1) >> (int)(8));
		update_irq_filter();
		prefetch_done_noirq();
		}
	}

	// stc.w ccr abs16
	private void op_17_stc_w_ccr_abs16()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(s16(m_IR[2]));
		write16(m_TMP1, (m_CCR << (int)(8)) | m_CCR);
		prefetch_done();
		}
	}

	// stc.w ccr abs32
	private void op_18_stc_w_ccr_abs32()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)((m_IR[2] << (int)(16)) | m_IR[3]);
		write16(m_TMP1, (m_CCR << (int)(8)) | m_CCR);
		prefetch_done();
		}
	}

	// ldc.w r32ph ccr
	private void op_19_ldc_w_r32ph_ccr()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)));
		r32_w(m_IR[1] >> (int)(4), m_TMP1+2);
		m_CCR = (uint)(read16(m_TMP1) >> (int)(8));
		update_irq_filter();
		prefetch_done_noirq();
		}
	}

	// stc.w ccr pr32h
	private void op_20_stc_w_ccr_pr32h()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) - 2);
		r32_w(m_IR[1] >> (int)(4), m_TMP1);
		write16(m_TMP1, (m_CCR << (int)(8)) | m_CCR);
		prefetch_done();
		}
	}

	// ldc.w r32d16h ccr
	private void op_21_ldc_w_r32d16h_ccr()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + s16(m_IR[2]));
		m_CCR = (uint)(read16(m_TMP1) >> (int)(8));
		update_irq_filter();
		prefetch_done_noirq();
		}
	}

	// stc.w ccr r32d16h
	private void op_22_stc_w_ccr_r32d16h()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + s16(m_IR[2]));
		write16(m_TMP1, (m_CCR << (int)(8)) | m_CCR);
		prefetch_done();
		}
	}

	// ldc.w r32d32hh ccr
	private void op_23_ldc_w_r32d32hh_ccr()
	{
		unchecked {
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[4] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + (m_IR[3] << (int)(16)) + m_IR[4]);
		m_CCR = (uint)(read16(m_TMP1) >> (int)(8));
		update_irq_filter();
		prefetch_done_noirq();
		}
	}

	// stc.w ccr r32d32hh
	private void op_24_stc_w_ccr_r32d32hh()
	{
		unchecked {
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[4] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) + (m_IR[3] << (int)(16)) + m_IR[4]);
		write16(m_TMP1, (m_CCR << (int)(8)) | m_CCR);
		prefetch_done();
		}
	}

	// sleep - -
	private void op_25_sleep()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_standby_pending)) {
			m_standby_time = total_cycles();
			notify_standby(1);
			suspend(SUSPEND_REASON_CLOCK, true);
			m_standby_cb(1);
		} else {
		if(!T(T(m_irq_vector))) {
			m_sleeping = true; return;
		}
			prefetch_done();
		}
		}
	}

	// mulxs.b r8h r16l
	private void op_26_mulxs_b_r8h_r16l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(s8(r16_r(m_IR[1])) * s8(r8_r(m_IR[1] >> (int)(4))));
		set_nz16(m_TMP1);
		r16_w(m_IR[1], m_TMP1);
		Internal(m_has_mac ? 2 : 11);
		prefetch_done();
		}
	}

	// mulxs.w r16h r32l
	private void op_27_mulxs_w_r16h_r32l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(s16(r32_r(m_IR[1])) * s16(r16_r(m_IR[1] >> (int)(4))));
		set_nz32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		Internal(m_has_mac ? 3 : 19);
		prefetch_done();
		}
	}

	// divxs.b r8h r16l
	private void op_28_divxs_b_r8h_r16l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(11);
		m_TMP1 = (uint)(s16(r16_r(m_IR[1])));
		m_TMP2 = (uint)(s8(r8_r(m_IR[1] >> (int)(4))));
		m_CCR = (uint)(m_CCR & (~(F_Z|F_N)));
		if(!T(T(m_TMP2))) {
			m_CCR = (uint)(m_CCR | (F_Z));
		} else {
			// Conditions:
			//    p = q*d + r
			//    abs(r) < abs(d)
			//    p and r are same sign or r=0
			// p = +20, d = +3 -> q =  6, r =  2
			// p = +20, d = -3 -> q = -7, r =  1
			// p = -20, d = +3 -> q = -6, r = -2
			// p = -20, d = -3 -> q =  7, r = -1
			int q, r;
			if(T(m_TMP2 & 0x80000000)) {
				if(T(m_TMP1 & 0x80000000)) { // - -
					q = (int)(((0u - m_TMP1)) / ((0u - m_TMP2)));
					r = (int)(-(((0u - m_TMP1)) % ((0u - m_TMP2))));
				} else {       // + -
					q = (int)(-(m_TMP1 / ((0u - m_TMP2))));
					r = (int)(m_TMP1 % ((0u - m_TMP2)));
				}
			} else {
				if(T(m_TMP1 & 0x80000000)) { // - +
					q = (int)(-(((0u - m_TMP1)) / m_TMP2));
					r = (int)(-(((0u - m_TMP1)) % m_TMP2));
				} else {       // + +
					q = (int)(m_TMP1 / m_TMP2);
					r = (int)(m_TMP1 % m_TMP2);
				}
			}
			if(T(q < 0))
				m_CCR = (uint)(m_CCR | (F_N));
			r16_w(m_IR[1], (q & 0xff) | ((r & 0xff) << (int)(8)));
		}
		prefetch_done();
		}
	}

	// divxs.w r16h r32l
	private void op_29_divxs_w_r16h_r32l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(19);
		m_TMP1 = (uint)(r32_r(m_IR[1]));
		m_TMP2 = (uint)(s16(r16_r(m_IR[1] >> (int)(4))));
		m_CCR = (uint)(m_CCR & (~(F_Z|F_N)));
		if(!T(T(m_TMP2))) {
			m_CCR = (uint)(m_CCR | (F_Z));
		} else {
			// Conditions:
			//    p = q*d + r
			//    abs(r) < abs(d)
			//    p and r are same sign or r=0
			// p = +20, d = +3 -> q =  6, r =  2
			// p = +20, d = -3 -> q = -7, r =  1
			// p = -20, d = +3 -> q = -6, r = -2
			// p = -20, d = -3 -> q =  7, r = -1
			int q, r;
			if(T(m_TMP2 & 0x80000000)) {
				if(T(m_TMP1 & 0x80000000)) { // - -
					q = (int)(((0u - m_TMP1)) / ((0u - m_TMP2)));
					r = (int)(-(((0u - m_TMP1)) % ((0u - m_TMP2))));
				} else {       // + -
					q = (int)(-(m_TMP1 / ((0u - m_TMP2))));
					r = (int)(m_TMP1 % ((0u - m_TMP2)));
				}
			} else {
				if(T(m_TMP1 & 0x80000000)) { // - +
					q = (int)(-(((0u - m_TMP1)) / m_TMP2));
					r = (int)(-(((0u - m_TMP1)) % m_TMP2));
				} else {       // + +
					q = (int)(m_TMP1 / m_TMP2);
					r = (int)(m_TMP1 % m_TMP2);
				}
			}
			if(T(q < 0))
				m_CCR = (uint)(m_CCR | (F_N));
			r32_w(m_IR[1], (q & 0xffff) | ((r & 0xffff) << (int)(16)));
		}
		prefetch_done();
		}
	}

	// or.l r32h r32l
	private void op_30_or_l_r32h_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) | r32_r(m_IR[1]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// xor.l r32h r32l
	private void op_31_xor_l_r32h_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) ^ r32_r(m_IR[1]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// and.l r32h r32l
	private void op_32_and_l_r32h_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(r32_r(m_IR[1] >> (int)(4)) & r32_r(m_IR[1]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[1], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// stc ccr r8l
	private void op_33_stc_ccr_r8l()
	{
		unchecked {
		r8_w(m_IR[0], m_CCR);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// ldc r8l ccr
	private void op_34_ldc_r8l_ccr()
	{
		unchecked {
		m_CCR = (uint)(r8_r(m_IR[0]));
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	// orc imm8 ccr
	private void op_35_orc_imm8_ccr()
	{
		unchecked {
		m_CCR = (uint)(m_CCR | (m_IR[0]));
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	// xorc imm8 ccr
	private void op_36_xorc_imm8_ccr()
	{
		unchecked {
		m_CCR = (uint)(m_CCR ^ (m_IR[0]));
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	// andc imm8 ccr
	private void op_37_andc_imm8_ccr()
	{
		unchecked {
		m_CCR = (uint)(m_CCR & (m_IR[0]));
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	// ldc imm8 ccr
	private void op_38_ldc_imm8_ccr()
	{
		unchecked {
		m_CCR = (uint)(m_IR[0]);
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	// add.b r8h r8l
	private void op_39_add_b_r8h_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_add8(r8_r(m_IR[0]), r8_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// add.w r16h r16l
	private void op_40_add_w_r16h_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_add16(r16_r(m_IR[0]), r16_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// inc.b one r8l
	private void op_41_inc_b_one_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_inc8(r8_r(m_IR[0]), 1));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// add.l r32h r32l
	private void op_42_add_l_r32h_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_add32(r32_r(m_IR[0]), r32_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// adds.l one r32l
	private void op_43_adds_l_one_r32l()
	{
		unchecked {
		r32_w(m_IR[0], r32_r(m_IR[0])+1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// inc.w one r16l
	private void op_44_inc_w_one_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_inc16(r16_r(m_IR[0]), 1));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// inc.l one r32l
	private void op_45_inc_l_one_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_inc32(r32_r(m_IR[0]), 1));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// adds.l two r32l
	private void op_46_adds_l_two_r32l()
	{
		unchecked {
		r32_w(m_IR[0], r32_r(m_IR[0])+2);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// adds.l four r32l
	private void op_47_adds_l_four_r32l()
	{
		unchecked {
		r32_w(m_IR[0], r32_r(m_IR[0])+4);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// inc.w two r16l
	private void op_48_inc_w_two_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_inc16(r16_r(m_IR[0]), 2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// inc.l two r32l
	private void op_49_inc_l_two_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_inc32(r32_r(m_IR[0]), 2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.b r8h r8l
	private void op_50_mov_b_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0] >> (int)(4)));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.w r16h r16l
	private void op_51_mov_w_r16h_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(r16_r(m_IR[0] >> (int)(4)));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// addx.b r8h r8l
	private void op_52_addx_b_r8h_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_addx8(r8_r(m_IR[0]), r8_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// daa.b r8l -
	private void op_53_daa_b_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP2 = (uint)(0);
		if(T(m_CCR & F_C)) {
			if(T(m_has_hc) && T(T(m_CCR & F_H))) {
				if(T((m_TMP1 & 0xf0) <= 0x30) && T((m_TMP1 & 0x0f) <= 3))
					m_TMP2 = (uint)(0x66);
			} else {
				if(T((m_TMP1 & 0xf0) <= 0x20))
					m_TMP2 = (uint)((m_TMP1 & 0x0f) <= 9 ? 0x60 : 0x66);
			}
		} else {
			if(T(m_has_hc) && T(T(m_CCR & F_H))) {
				if(T((m_TMP1 & 0x0f) <= 3))
					m_TMP2 = (uint)((m_TMP1 & 0xf0) <= 0x90 ? 0x06 : 0x66);
			} else {
				if(T((m_TMP1 & 0x0f) <= 9))
					m_TMP2 = (uint)((m_TMP1 & 0xf0) <= 0x90 ? 0x00 : 0x60);
				else
					m_TMP2 = (uint)((m_TMP1 & 0xf0) <= 0x80 ? 0x06 : 0x66);
			}
		}
		r8_w(m_IR[0], do_add8(m_TMP1, m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.l r32h r32l
	private void op_54_mov_l_r32h_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shll.b r8l -
	private void op_55_shll_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_shll8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shll.w r16l -
	private void op_56_shll_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_shll16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shll.l r32l -
	private void op_57_shll_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_shll32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shal.b r8l -
	private void op_58_shal_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_shal8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shal.w r16l -
	private void op_59_shal_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_shal16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shal.l r32l -
	private void op_60_shal_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_shal32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shlr.b r8l -
	private void op_61_shlr_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_shlr8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shlr.w r16l -
	private void op_62_shlr_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_shlr16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shlr.l r32l -
	private void op_63_shlr_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_shlr32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shar.b r8l -
	private void op_64_shar_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_shar8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shar.w r16l -
	private void op_65_shar_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_shar16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// shar.l r32l -
	private void op_66_shar_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_shar32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotxl.b r8l -
	private void op_67_rotxl_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_rotxl8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotxl.w r16l -
	private void op_68_rotxl_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_rotxl16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotxl.l r32l -
	private void op_69_rotxl_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_rotxl32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotl.b r8l -
	private void op_70_rotl_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_rotl8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotl.w r16l -
	private void op_71_rotl_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_rotl16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotl.l r32l -
	private void op_72_rotl_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_rotl32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotxr.b r8l -
	private void op_73_rotxr_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_rotxr8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotxr.w r16l -
	private void op_74_rotxr_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_rotxr16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotxr.l r32l -
	private void op_75_rotxr_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_rotxr32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotr.b r8l -
	private void op_76_rotr_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_rotr8(r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotr.w r16l -
	private void op_77_rotr_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_rotr16(r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// rotr.l r32l -
	private void op_78_rotr_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_rotr32(r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// or.b r8h r8l
	private void op_79_or_b_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0] >> (int)(4)) | r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// xor.b r8h r8l
	private void op_80_xor_b_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0] >> (int)(4)) ^ r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// and.b r8h r8l
	private void op_81_and_b_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0] >> (int)(4)) & r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// not.b r8l -
	private void op_82_not_b_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(~r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// not.w r16l -
	private void op_83_not_w_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(~r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// not.l r32l -
	private void op_84_not_l_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(~r32_r(m_IR[0]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// extu.w r16l -
	private void op_85_extu_w_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(u8(r16_r(m_IR[0])));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// extu.l r32l -
	private void op_86_extu_l_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(u16(r32_r(m_IR[0])));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// neg.b r8l -
	private void op_87_neg_b_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_sub8(0, r8_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// neg.w r16l -
	private void op_88_neg_w_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_sub16(0, r16_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// neg.l r32l -
	private void op_89_neg_l_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_sub32(0, r32_r(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// exts.w r16l -
	private void op_90_exts_w_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(s8(r16_r(m_IR[0])));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// exts.l r32l -
	private void op_91_exts_l_r32l()
	{
		unchecked {
		m_TMP1 = (uint)(s16(r32_r(m_IR[0])));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// sub.b r8h r8l
	private void op_92_sub_b_r8h_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_sub8(r8_r(m_IR[0]), r8_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// sub.w r16h r16l
	private void op_93_sub_w_r16h_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_sub16(r16_r(m_IR[0]), r16_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// dec.b one r8l
	private void op_94_dec_b_one_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_dec8(r8_r(m_IR[0]), 1));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// sub.l r32h r32l
	private void op_95_sub_l_r32h_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_sub32(r32_r(m_IR[0]), r32_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// subs.l one r32l
	private void op_96_subs_l_one_r32l()
	{
		unchecked {
		r32_w(m_IR[0], r32_r(m_IR[0])-1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// dec.w one r16l
	private void op_97_dec_w_one_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_dec16(r16_r(m_IR[0]), 1));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// dec.l one r32l
	private void op_98_dec_l_one_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_dec32(r32_r(m_IR[0]), 1));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// subs.l two r32l
	private void op_99_subs_l_two_r32l()
	{
		unchecked {
		r32_w(m_IR[0], r32_r(m_IR[0])-2);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// subs.l four r32l
	private void op_100_subs_l_four_r32l()
	{
		unchecked {
		r32_w(m_IR[0], r32_r(m_IR[0])-4);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// dec.w two r16l
	private void op_101_dec_w_two_r16l()
	{
		unchecked {
		r16_w(m_IR[0], do_dec16(r16_r(m_IR[0]), 2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// dec.l two r32l
	private void op_102_dec_l_two_r32l()
	{
		unchecked {
		r32_w(m_IR[0], do_dec32(r32_r(m_IR[0]), 2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// cmp.b r8h r8l
	private void op_103_cmp_b_r8h_r8l()
	{
		unchecked {
		do_sub8(r8_r(m_IR[0]), r8_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// cmp.w r16h r16l
	private void op_104_cmp_w_r16h_r16l()
	{
		unchecked {
		do_sub16(r16_r(m_IR[0]), r16_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// subx.b r8h r8l
	private void op_105_subx_b_r8h_r8l()
	{
		unchecked {
		r8_w(m_IR[0], do_subx8(r8_r(m_IR[0]), r8_r(m_IR[0] >> (int)(4))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// das.b r8l -
	private void op_106_das_b_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP2 = (uint)(0);
		if(T(m_CCR & F_C)) {
			if(T(m_has_hc) && T(T(m_CCR & F_H))) {
				if(T((m_TMP1 & 0xf0) >= 0x60) && T((m_TMP1 & 0x0f) >= 6))
					m_TMP2 = (uint)(0x9a);
			} else {
				if(T((m_TMP1 & 0xf0) >= 0x70) && T((m_TMP1 & 0x0f) <= 9))
					m_TMP2 = (uint)(0xa0);
			}
		} else {
			if(T(m_has_hc) && T(T(m_CCR & F_H))) {
				if(T((m_TMP1 & 0xf0) <= 0x80) && T((m_TMP1 & 0x0f) >= 6))
					m_TMP2 = (uint)(0xfa);
			}
		}
		r8_w(m_IR[0], do_add8(m_TMP1, m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// cmp.l r32h r32l
	private void op_107_cmp_l_r32h_r32l()
	{
		unchecked {
		do_sub32(r32_r(m_IR[0]), r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.b abs8 r8u
	private void op_108_mov_b_abs8_r8u()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read8(0xffffff00 | m_IR[0]));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0] >> (int)(8), m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r8u abs8
	private void op_109_mov_b_r8u_abs8()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r8_r(m_IR[0] >> (int)(8)));
		set_nzv8(m_TMP1);
		write8(0xffffff00 | m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// bt rel8 -
	private void op_110_bt_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(true))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bf rel8 -
	private void op_111_bf_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(false))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bhi rel8 -
	private void op_112_bhi_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & (F_C|F_Z))))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bls rel8 -
	private void op_113_bls_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & (F_C|F_Z)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bcc rel8 -
	private void op_114_bcc_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_C)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bcs rel8 -
	private void op_115_bcs_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_C))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bne rel8 -
	private void op_116_bne_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_Z)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// beq rel8 -
	private void op_117_beq_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_Z))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bvc rel8 -
	private void op_118_bvc_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_V)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bvs rel8 -
	private void op_119_bvs_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_V))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bpl rel8 -
	private void op_120_bpl_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_N)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bmi rel8 -
	private void op_121_bmi_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_N))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bge rel8 -
	private void op_122_bge_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// blt rel8 -
	private void op_123_blt_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bgt rel8 -
	private void op_124_bgt_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(T(m_CCR & F_Z)) || T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// ble rel8 -
	private void op_125_ble_rel8()
	{
		unchecked {
		m_TMP1 = (uint)(m_PC + s8(m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(T(m_CCR & F_Z)) || T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// mulxu.b r8h r16l
	private void op_126_mulxu_b_r8h_r16l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		r16_w(m_IR[0], u8(r16_r(m_IR[0])) * r8_r(m_IR[0] >> (int)(4)));
		Internal(m_has_mac ? 2 : 11);
		prefetch_done();
		}
	}

	// divxu.b r8h r16l
	private void op_127_divxu_b_r8h_r16l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(11);
		m_TMP1 = (uint)(r16_r(m_IR[0]));
		m_TMP2 = (uint)(r8_r(m_IR[0] >> (int)(4)));
		m_CCR = (uint)(m_CCR & (~(F_Z|F_N)));
		if(T(m_TMP2 & 0x80))
			m_CCR = (uint)(m_CCR | (F_N));
		if(!T(T(m_TMP2))) {
			m_CCR = (uint)(m_CCR | (F_Z));
		} else {
			int q = (int)(m_TMP1 / m_TMP2);
			int r = (int)(m_TMP1 % m_TMP2);
			r16_w(m_IR[0], (q & 0xff) | ((r & 0xff) << (int)(8)));
		}
		prefetch_done();
		}
	}

	// mulxu.w r16h r32l
	private void op_128_mulxu_w_r16h_r32l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		r32_w(m_IR[0], u16(r32_r(m_IR[0])) * r16_r(m_IR[0] >> (int)(4)));
		Internal(m_has_mac ? 3 : 19);
		prefetch_done();
		}
	}

	// divxu.w r16h r32l
	private void op_129_divxu_w_r16h_r32l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(11);
		m_TMP1 = (uint)(r32_r(m_IR[0]));
		m_TMP2 = (uint)(r16_r(m_IR[0] >> (int)(4)));
		m_CCR = (uint)(m_CCR & (~(F_Z|F_N)));
		if(T(m_TMP2 & 0x80))
			m_CCR = (uint)(m_CCR | (F_N));
		if(!T(T(m_TMP2))) {
			m_CCR = (uint)(m_CCR | (F_Z));
		} else {
			int q = (int)(m_TMP1 / m_TMP2);
			int r = (int)(m_TMP1 % m_TMP2);
			r32_w(m_IR[0], (q & 0xffff) | ((r & 0xffff) << (int)(16)));
		}
		prefetch_done();
		}
	}

	// rts - -
	private void op_130_rts()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(7));
		if(T(m_mode_advanced)) {
			m_TMP2 = (uint)(read16(m_TMP1) << (int)(16));
			m_TMP2 = (uint)(m_TMP2 | (read16(m_TMP1+2)));
			r32_w(7, m_TMP1+4);
		} else {
			m_TMP2 = (uint)(read16(m_TMP1));
			r32_w(7, m_TMP1+2);
		}
		Internal(1);
		m_PC = (uint)(m_TMP2);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bsr rel8 -
	private void op_131_bsr_rel8()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_TMP2 = (uint)(m_PC);
		m_PC = (uint)(m_PC + (s8(m_IR[0])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(r32_r(7) - 4);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2 >> (int)(16));
			write16(m_TMP1+2, m_TMP2);
		} else {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2);
		}
		prefetch_done();
		}
	}

	// rte - -
	private void op_132_rte()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(7));
		if(T(exr_in_stack())) {
			m_EXR = (uint)((read16(m_TMP1) >> (int)(8)) | EXR_NC);
			m_TMP1 = (uint)(m_TMP1 + (2));
		}
		m_TMP2 = (uint)(read16(m_TMP1));
		m_CCR = (uint)(m_TMP2 >> (int)(8));
		if(T(m_mode_advanced)) {
			m_TMP2 = (uint)((m_TMP2 & 0xff) << (int)(16));
			m_TMP2 = (uint)(m_TMP2 | (read16(m_TMP1+2)));
		} else {
			m_TMP2 = (uint)(read16(m_TMP1+2));
		}
		r32_w(7, m_TMP1+4);
		Internal(1);
		m_PC = (uint)(m_TMP2);
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_notrace();
		}
	}

	// trapa imm2 -
	private void op_133_trapa_imm2()
	{
		unchecked {
		Internal(1);
		m_TMP1 = (uint)(r32_r(7) - 2);
		r32_w(7, m_TMP1);
		write16(m_TMP1, m_NPC);
		m_TMP1 = (uint)(r32_r(7) - 2);
		r32_w(7, m_TMP1);
		write16(m_TMP1, (m_CCR << (int)(8)) | ((m_NPC >> (int)(16)) & 0xff));
		if(T(exr_in_stack())) {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_EXR << (int)(8));
		}
		m_taken_irq_vector = (int)(trapa_setup() + ((m_IR[0] >> (int)(4)) & 3));
		if(T(m_mode_advanced)) {
			m_IR[0] = (uint)(read16i(4*m_taken_irq_vector));
			m_IR[1] = (uint)(read16i(4*m_taken_irq_vector+2));
			m_PC = (uint)((m_IR[0] << (int)(16)) | m_IR[1]);
		} else {
			m_PC = (uint)(read16i(2*m_taken_irq_vector));
		}
		Internal(1);
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bt rel16 -
	private void op_134_bt_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(true))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bf rel16 -
	private void op_135_bf_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(false))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bhi rel16 -
	private void op_136_bhi_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & (F_C|F_Z))))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bls rel16 -
	private void op_137_bls_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & (F_C|F_Z)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bcc rel16 -
	private void op_138_bcc_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_C)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bcs rel16 -
	private void op_139_bcs_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_C))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bne rel16 -
	private void op_140_bne_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_Z)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// beq rel16 -
	private void op_141_beq_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_Z))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bvc rel16 -
	private void op_142_bvc_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_V)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bvs rel16 -
	private void op_143_bvs_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_V))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bpl rel16 -
	private void op_144_bpl_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(m_CCR & F_N)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bmi rel16 -
	private void op_145_bmi_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(m_CCR & F_N))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bge rel16 -
	private void op_146_bge_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// blt rel16 -
	private void op_147_blt_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bgt rel16 -
	private void op_148_bgt_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(!T(T(T(m_CCR & F_Z)) || T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V)))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// ble rel16 -
	private void op_149_ble_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_PC + s16(m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP2 = (uint)(read16i(m_TMP1));
		if(T(T(m_CCR & F_Z)) || T((m_CCR & (F_N|F_V)) == F_N) || T((m_CCR & (F_N|F_V)) == F_V))
			prefetch_switch(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// jmp r32h -
	private void op_150_jmp_r32h()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_PC = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// jmp abs24e -
	private void op_151_jmp_abs24e()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_PC = (uint)(((m_IR[0] & 0xff) << (int)(16)) | m_IR[1]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// jmp abs8i -
	private void op_152_jmp_abs8i()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(read16(m_IR[0] & 0xff) << (int)(16));
			m_TMP1 = (uint)(m_TMP1 | (read16((m_IR[0] & 0xff) + 2)));
			m_PC = (uint)(m_TMP1);
		} else {
			m_PC = (uint)(read16(m_IR[0] & 0xff));
		}
		Internal(1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bsr rel16 -
	private void op_153_bsr_rel16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP2 = (uint)(m_PC);
		m_PC = (uint)(m_PC + (s16(m_IR[1])));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(r32_r(7) - 4);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2 >> (int)(16));
			write16(m_TMP1+2, m_TMP2);
		} else {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2);
		}
		prefetch_done();
		}
	}

	// jsr r32h -
	private void op_154_jsr_r32h()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_TMP2 = (uint)(m_PC);
		m_PC = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(r32_r(7) - 4);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2 >> (int)(16));
			write16(m_TMP1+2, m_TMP2);
		} else {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2);
		}
		prefetch_done();
		}
	}

	// jsr abs24e -
	private void op_155_jsr_abs24e()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP2 = (uint)(m_PC);
		m_PC = (uint)(((m_IR[0] & 0xff) << (int)(16)) | m_IR[1]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(r32_r(7) - 4);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2 >> (int)(16));
			write16(m_TMP1+2, m_TMP2);
		} else {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2);
		}
		prefetch_done();
		}
	}

	// jsr abs8i -
	private void op_156_jsr_abs8i()
	{
		unchecked {
		m_PIR = (uint)(read16i(m_PC));
		m_TMP2 = (uint)(m_PC);
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(read16(m_IR[0] & 0xff) << (int)(16));
			m_TMP1 = (uint)(m_TMP1 | (read16((m_IR[0] & 0xff) + 2)));
			m_PC = (uint)(m_TMP1);
		} else {
			m_PC = (uint)(read16(m_IR[0] & 0xff));
		}
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_mode_advanced)) {
			m_TMP1 = (uint)(r32_r(7) - 4);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2 >> (int)(16));
			write16(m_TMP1+2, m_TMP2);
		} else {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_TMP2);
		}
		prefetch_done();
		}
	}

	// bset r8h r8l
	private void op_157_bset_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((r8_r(m_IR[0] >> (int)(4))) & 7))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bnot r8h r8l
	private void op_158_bnot_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP1 = (uint)(m_TMP1 ^ (1 << (int)(((r8_r(m_IR[0] >> (int)(4))) & 7))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bclr r8h r8l
	private void op_159_bclr_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((r8_r(m_IR[0] >> (int)(4))) & 7)))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// btst r8h r8l
	private void op_160_btst_r8h_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_TMP1 & (1 << (int)(((r8_r(m_IR[0] >> (int)(4))) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_Z));
		else
			m_CCR = (uint)(m_CCR | (F_Z));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// or.w r16h r16l
	private void op_161_or_w_r16h_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(r16_r(m_IR[0] >> (int)(4)) | r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// xor.w r16h r16l
	private void op_162_xor_w_r16h_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(r16_r(m_IR[0] >> (int)(4)) ^ r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// and.w r16h r16l
	private void op_163_and_w_r16h_r16l()
	{
		unchecked {
		m_TMP1 = (uint)(r16_r(m_IR[0] >> (int)(4)) & r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bst imm3 r8l
	private void op_164_bst_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_CCR & F_C))
			m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[0] >> (int)(4)) & 7))));
		else
			m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[0] >> (int)(4)) & 7)))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bist imm3 r8l
	private void op_165_bist_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(!T(T(m_CCR & F_C)))
			m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[0] >> (int)(4)) & 7))));
		else
			m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[0] >> (int)(4)) & 7)))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.b r32ih r8l
	private void op_166_mov_b_r32ih_r8l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read8(r32_r(m_IR[0] >> (int)(4))));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r8l r32ih
	private void op_167_mov_b_r8l_r32ih()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		write8(r32_r(m_IR[0] >> (int)(4)), m_TMP1);
		prefetch_done();
		}
	}

	// mov.w r32ih r16l
	private void op_168_mov_w_r32ih_r16l()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read16(r32_r(m_IR[0] >> (int)(4))));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.w r16l r32ih
	private void op_169_mov_w_r16l_r32ih()
	{
		unchecked {
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		write16(r32_r(m_IR[0] >> (int)(4)), m_TMP1);
		prefetch_done();
		}
	}

	// mov.b abs16 r8l
	private void op_170_mov_b_abs16_r8l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read8(s16(m_IR[1])));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.b abs32 r8l
	private void op_171_mov_b_abs32_r8l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read8((m_IR[1] << (int)(16)) | m_IR[2]));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// movfpe abs16 r8l
	private void op_172_movfpe_abs16_r8l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		// TODO: timing
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read8(s16(m_IR[1])));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r8l abs16
	private void op_173_mov_b_r8l_abs16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		write8(s16(m_IR[1]), m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r8l abs32
	private void op_174_mov_b_r8l_abs32()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		write8((m_IR[1] << (int)(16)) | m_IR[2], m_TMP1);
		prefetch_done();
		}
	}

	// movtpe r8l abs16
	private void op_175_movtpe_r8l_abs16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		// TODO: timing
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		set_nzv8(m_TMP1);
		write8(s16(m_IR[1]), m_TMP1);
		prefetch_done();
		}
	}

	// mov.w abs16 r16l
	private void op_176_mov_w_abs16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read16(s16(m_IR[1])));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.w abs32 r16l
	private void op_177_mov_w_abs32_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(read16((m_IR[1] << (int)(16)) | m_IR[2]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.w r16l abs16
	private void op_178_mov_w_r16l_abs16()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		write16(s16(m_IR[1]), m_TMP1);
		prefetch_done();
		}
	}

	// mov.w r16l abs32
	private void op_179_mov_w_r16l_abs32()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		write16((m_IR[1] << (int)(16)) | m_IR[2], m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r32ph r8l
	private void op_180_mov_b_r32ph_r8l()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP2 = (uint)(m_TMP2 + (1));
		r32_w(m_IR[0] >> (int)(4), m_TMP2);
		set_nzv8(m_TMP1);
		r8_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r8l pr32h
	private void op_181_mov_b_r8l_pr32h()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP2 = (uint)(m_TMP2 - (1));
		r32_w(m_IR[0] >> (int)(4), m_TMP2);
		set_nzv8(m_TMP1);
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// mov.w r32ph r16l
	private void op_182_mov_w_r32ph_r16l()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP1 = (uint)(read16(m_TMP2));
		m_TMP2 = (uint)(m_TMP2 + (2));
		r32_w(m_IR[0] >> (int)(4), m_TMP2);
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		prefetch_done();
		}
	}

	// mov.w r16l pr32h
	private void op_183_mov_w_r16l_pr32h()
	{
		unchecked {
		m_TMP1 = (uint)(r16_r(m_IR[0]));
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		Internal(1);
		m_TMP2 = (uint)(m_TMP2 - (2));
		r32_w(m_IR[0] >> (int)(4), m_TMP2);
		set_nzv16(m_TMP1);
		write16(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// mov.b r32d16h r8l
	private void op_184_mov_b_r32d16h_r8l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + s16(m_IR[1]));
		m_TMP2 = (uint)(read8(m_TMP1));
		set_nzv8(m_TMP2);
		r8_w(m_IR[0], m_TMP2);
		prefetch_done();
		}
	}

	// mov.b r8l r32d16h
	private void op_185_mov_b_r8l_r32d16h()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + s16(m_IR[1]));
		m_TMP2 = (uint)(r8_r(m_IR[0]));
		set_nzv8(m_TMP2);
		write8(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// mov.w r32d16h r16l
	private void op_186_mov_w_r32d16h_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + s16(m_IR[1]));
		m_TMP2 = (uint)(read16(m_TMP1));
		set_nzv16(m_TMP2);
		r16_w(m_IR[0], m_TMP2);
		prefetch_done();
		}
	}

	// mov.w r16l r32d16h
	private void op_187_mov_w_r16l_r32d16h()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + s16(m_IR[1]));
		m_TMP2 = (uint)(r16_r(m_IR[0]));
		set_nzv16(m_TMP2);
		write16(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// bset imm3 r8l
	private void op_188_bset_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[0] >> (int)(4)) & 7))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bnot imm3 r8l
	private void op_189_bnot_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP1 = (uint)(m_TMP1 ^ (1 << (int)(((m_IR[0] >> (int)(4)) & 7))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bclr imm3 r8l
	private void op_190_bclr_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[0] >> (int)(4)) & 7)))));
		r8_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// btst imm3 r8l
	private void op_191_btst_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_Z));
		else
			m_CCR = (uint)(m_CCR | (F_Z));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bor imm3 r8l
	private void op_192_bor_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR | (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bior imm3 r8l
	private void op_193_bior_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR | (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bxor imm3 r8l
	private void op_194_bxor_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR ^ (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bixor imm3 r8l
	private void op_195_bixor_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR ^ (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// band imm3 r8l
	private void op_196_band_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// biand imm3 r8l
	private void op_197_biand_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bld imm3 r8l
	private void op_198_bld_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR | (F_C));
		else
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bild imm3 r8l
	private void op_199_bild_imm3_r8l()
	{
		unchecked {
		m_TMP1 = (uint)(r8_r(m_IR[0]));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[0] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR | (F_C));
		else
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.b r32d32hh r8l
	private void op_200_mov_b_r32d32hh_r8l()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + (m_IR[2] << (int)(16)) + m_IR[3]);
		m_TMP2 = (uint)(read8(m_TMP1));
		set_nzv8(m_TMP2);
		r8_w(m_IR[1], m_TMP2);
		prefetch_done();
		}
	}

	// mov.b r8l r32d32hh
	private void op_201_mov_b_r8l_r32d32hh()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + (m_IR[2] << (int)(16)) + m_IR[3]);
		m_TMP2 = (uint)(r8_r(m_IR[1]));
		set_nzv8(m_TMP2);
		write8(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// mov.w r32d32hh r16l
	private void op_202_mov_w_r32d32hh_r16l()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + (m_IR[2] << (int)(16)) + m_IR[3]);
		m_TMP2 = (uint)(read16(m_TMP1));
		set_nzv16(m_TMP2);
		r16_w(m_IR[1], m_TMP2);
		prefetch_done();
		}
	}

	// mov.w r16l r32d32hh
	private void op_203_mov_w_r16l_r32d32hh()
	{
		unchecked {
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[3] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0] >> (int)(4)) + (m_IR[2] << (int)(16)) + m_IR[3]);
		m_TMP2 = (uint)(r16_r(m_IR[1]));
		set_nzv16(m_TMP2);
		write16(m_TMP1, m_TMP2);
		prefetch_done();
		}
	}

	// mov.w imm16 r16l
	private void op_204_mov_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		set_nzv16(m_IR[1]);
		r16_w(m_IR[0], m_IR[1]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// add.w imm16 r16l
	private void op_205_add_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		r16_w(m_IR[0], do_add16(r16_r(m_IR[0]), m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// cmp.w imm16 r16l
	private void op_206_cmp_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		do_sub16(r16_r(m_IR[0]), m_IR[1]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// sub.w imm16 r16l
	private void op_207_sub_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		r16_w(m_IR[0], do_sub16(r16_r(m_IR[0]), m_IR[1]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// or.w imm16 r16l
	private void op_208_or_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_IR[1] | r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// xor.w imm16 r16l
	private void op_209_xor_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_IR[1] ^ r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// and.w imm16 r16l
	private void op_210_and_w_imm16_r16l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_IR[1] & r16_r(m_IR[0]));
		set_nzv16(m_TMP1);
		r16_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.l imm32 r32l
	private void op_211_mov_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)((m_IR[1] << (int)(16)) | m_IR[2]);
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// add.l imm32 r32l
	private void op_212_add_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		r32_w(m_IR[0], do_add32(r32_r(m_IR[0]), (m_IR[1] << (int)(16)) | m_IR[2]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// cmp.l imm32 r32l
	private void op_213_cmp_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		do_sub32(r32_r(m_IR[0]), (m_IR[1] << (int)(16)) | m_IR[2]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// sub.l imm32 r32l
	private void op_214_sub_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		r32_w(m_IR[0], do_sub32(r32_r(m_IR[0]), (m_IR[1] << (int)(16)) | m_IR[2]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// or.l imm32 r32l
	private void op_215_or_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0]) | ((m_IR[1] << (int)(16)) | m_IR[2]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// xor.l imm32 r32l
	private void op_216_xor_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0]) ^ ((m_IR[1] << (int)(16)) | m_IR[2]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// and.l imm32 r32l
	private void op_217_and_l_imm32_r32l()
	{
		unchecked {
		m_IR[1] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_IR[2] = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(r32_r(m_IR[0]) & ((m_IR[1] << (int)(16)) | m_IR[2]));
		set_nzv32(m_TMP1);
		r32_w(m_IR[0], m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// eepmov.b - -
	private void op_218_eepmov_b()
	{
		unchecked {
		while(T(r8_r(4+8))) {
			m_TMP1 = (uint)(read8(r32_r(5)));
			write8(r32_r(6), m_TMP1);
			r32_w(5, r32_r(5)+1);
			r32_w(6, r32_r(6)+1);
			r8_w(4+8, r8_r(4+8)-1);
		}
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// eepmov.w - -
	private void op_219_eepmov_w()
	{
		unchecked {
		while(T(r16_r(4))) {
			m_TMP1 = (uint)(read8(r32_r(5)));
			write8(r32_r(6), m_TMP1);
			r32_w(5, r32_r(5)+1);
			r32_w(6, r32_r(6)+1);
			r16_w(4, r16_r(4)-1);
		}
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// btst r8h r32ihh
	private void op_220_btst_r8h_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_Z));
		else
			m_CCR = (uint)(m_CCR | (F_Z));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// btst imm3 r32ihh
	private void op_221_btst_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_Z));
		else
			m_CCR = (uint)(m_CCR | (F_Z));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bor imm3 r32ihh
	private void op_222_bor_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR | (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bior imm3 r32ihh
	private void op_223_bior_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR | (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bxor imm3 r32ihh
	private void op_224_bxor_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR ^ (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bixor imm3 r32ihh
	private void op_225_bixor_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR ^ (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// band imm3 r32ihh
	private void op_226_band_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// biand imm3 r32ihh
	private void op_227_biand_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bld imm3 r32ihh
	private void op_228_bld_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR | (F_C));
		else
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bild imm3 r32ihh
	private void op_229_bild_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR | (F_C));
		else
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bset r8h r32ihh
	private void op_230_bset_r8h_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bnot r8h r32ihh
	private void op_231_bnot_r8h_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 ^ (1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bclr r8h r32ihh
	private void op_232_bclr_r8h_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7)))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bst imm3 r32ihh
	private void op_233_bst_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_CCR & F_C))
			m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		else
			m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[1] >> (int)(4)) & 7)))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bist imm3 r32ihh
	private void op_234_bist_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_CCR & F_C)))
			m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		else
			m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[1] >> (int)(4)) & 7)))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bset imm3 r32ihh
	private void op_235_bset_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bnot imm3 r32ihh
	private void op_236_bnot_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 ^ (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bclr imm3 r32ihh
	private void op_237_bclr_imm3_r32ihh()
	{
		unchecked {
		m_TMP2 = (uint)(r32_r(m_IR[0] >> (int)(4)));
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[1] >> (int)(4)) & 7)))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// btst r8h abs8
	private void op_238_btst_r8h_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_Z));
		else
			m_CCR = (uint)(m_CCR | (F_Z));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// btst imm3 abs8
	private void op_239_btst_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_Z));
		else
			m_CCR = (uint)(m_CCR | (F_Z));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bor imm3 abs8
	private void op_240_bor_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR | (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bior imm3 abs8
	private void op_241_bior_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR | (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bxor imm3 abs8
	private void op_242_bxor_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR ^ (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bixor imm3 abs8
	private void op_243_bixor_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR ^ (F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// band imm3 abs8
	private void op_244_band_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// biand imm3 abs8
	private void op_245_biand_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bld imm3 abs8
	private void op_246_bld_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7)))))
			m_CCR = (uint)(m_CCR | (F_C));
		else
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bild imm3 abs8
	private void op_247_bild_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		if(!T(T(m_TMP1 & (1 << (int)(((m_IR[1] >> (int)(4)) & 7))))))
			m_CCR = (uint)(m_CCR | (F_C));
		else
			m_CCR = (uint)(m_CCR & (~F_C));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// bset r8h abs8
	private void op_248_bset_r8h_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bnot r8h abs8
	private void op_249_bnot_r8h_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 ^ (1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bclr r8h abs8
	private void op_250_bclr_r8h_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((r8_r(m_IR[1] >> (int)(4))) & 7)))));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bst imm3 abs8
	private void op_251_bst_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(T(m_CCR & F_C))
			m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		else
			m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[1] >> (int)(4)) & 7)))));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bist imm3 abs8
	private void op_252_bist_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		if(!T(T(m_CCR & F_C)))
			m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		else
			m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[1] >> (int)(4)) & 7)))));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bset imm3 abs8
	private void op_253_bset_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_TMP1 | (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bnot imm3 abs8
	private void op_254_bnot_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_TMP1 ^ (1 << (int)(((m_IR[1] >> (int)(4)) & 7))));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// bclr imm3 abs8
	private void op_255_bclr_imm3_abs8()
	{
		unchecked {
		m_TMP2 = (uint)(0xffffff00 | m_IR[0]);
		m_TMP1 = (uint)(read8(m_TMP2));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		m_TMP1 = (uint)(m_TMP1 & (~(1 << (int)(((m_IR[1] >> (int)(4)) & 7)))));
		write8(m_TMP2, m_TMP1);
		prefetch_done();
		}
	}

	// add.b imm8 r8u
	private void op_256_add_b_imm8_r8u()
	{
		unchecked {
		r8_w(m_IR[0] >> (int)(8), do_add8(r8_r(m_IR[0] >> (int)(8)), m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// addx.b imm8 r8u
	private void op_257_addx_b_imm8_r8u()
	{
		unchecked {
		r8_w(m_IR[0] >> (int)(8), do_addx8(r8_r(m_IR[0] >> (int)(8)), m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// cmp.b imm8 r8u
	private void op_258_cmp_b_imm8_r8u()
	{
		unchecked {
		do_sub8(r8_r(m_IR[0] >> (int)(8)), m_IR[0]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// subx.b imm8 r8u
	private void op_259_subx_b_imm8_r8u()
	{
		unchecked {
		r8_w(m_IR[0] >> (int)(8), do_subx8(r8_r(m_IR[0] >> (int)(8)), m_IR[0]));
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// or.b imm8 r8u
	private void op_260_or_b_imm8_r8u()
	{
		unchecked {
		m_TMP1 = (uint)(m_IR[0] | r8_r(m_IR[0] >> (int)(8)));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0] >> (int)(8), m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// xor.b imm8 r8u
	private void op_261_xor_b_imm8_r8u()
	{
		unchecked {
		m_TMP1 = (uint)(m_IR[0] ^ r8_r(m_IR[0] >> (int)(8)));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0] >> (int)(8), m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// and.b imm8 r8u
	private void op_262_and_b_imm8_r8u()
	{
		unchecked {
		m_TMP1 = (uint)(m_IR[0] & r8_r(m_IR[0] >> (int)(8)));
		set_nzv8(m_TMP1);
		r8_w(m_IR[0] >> (int)(8), m_TMP1);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	// mov.b imm8 r8u
	private void op_263_mov_b_imm8_r8u()
	{
		unchecked {
		set_nzv8(m_IR[0]);
		r8_w(m_IR[0] >> (int)(8), m_IR[0]);
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done();
		}
	}

	private void state_reset()
	{
		unchecked {
		m_CCR = (uint)(m_CCR | ((m_has_hc ? F_I : F_H)));
		m_EXR = (uint)(EXR_I | EXR_NC);
		if(T(m_mode_advanced)) {
			m_IR[0] = (uint)(read16i(0));
			m_IR[1] = (uint)(read16i(2));
			m_PC = (uint)((m_IR[0] << (int)(16)) | m_IR[1]);
		} else {
			m_PC = (uint)(read16i(0));
		}
		update_irq_filter();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	private void state_irq()
	{
		unchecked {
		Internal(1);
		m_TMP1 = (uint)(r32_r(7) - 2);
		r32_w(7, m_TMP1);
		write16(m_TMP1, m_NPC);
		m_TMP1 = (uint)(r32_r(7) - 2);
		r32_w(7, m_TMP1);
		write16(m_TMP1, (m_CCR << (int)(8)) | ((m_NPC >> (int)(16)) & 0xff));
		if(T(exr_in_stack())) {
			m_TMP1 = (uint)(r32_r(7) - 2);
			r32_w(7, m_TMP1);
			write16(m_TMP1, m_EXR << (int)(8));
		}
		if(T(m_mode_advanced)) {
			m_IR[0] = (uint)(read16i(4*m_taken_irq_vector));
			m_IR[1] = (uint)(read16i(4*m_taken_irq_vector+2));
			m_PC = (uint)((m_IR[0] << (int)(16)) | m_IR[1]);
		} else {
			m_PC = (uint)(read16i(2*m_taken_irq_vector));
		}
		Internal(1);
		irq_setup();
		update_irq_filter();
		interrupt_taken();
		m_NPC = (uint)(m_PC & 0xffffff);
		m_PIR = (uint)(read16i(m_PC));
		m_PC = (uint)(m_PC + (2));
		prefetch_done_noirq();
		}
	}

	private static readonly OpInfo[] Ops =
	{
		new OpInfo(new ushort[] { 0x0000 }, new ushort[] { 0xffff }, 0, "nop", "-", "-"),
		new OpInfo(new ushort[] { 0x0100, 0x6900 }, new ushort[] { 0xffff, 0xff88 }, 0, "mov.l", "r32ih", "r32l"),
		new OpInfo(new ushort[] { 0x0100, 0x6980 }, new ushort[] { 0xffff, 0xff88 }, 0, "mov.l", "r32l", "r32ih"),
		new OpInfo(new ushort[] { 0x0100, 0x6b00 }, new ushort[] { 0xffff, 0xfff8 }, 0, "mov.l", "abs16", "r32l"),
		new OpInfo(new ushort[] { 0x0100, 0x6b20 }, new ushort[] { 0xffff, 0xfff8 }, 0, "mov.l", "abs32", "r32l"),
		new OpInfo(new ushort[] { 0x0100, 0x6b80 }, new ushort[] { 0xffff, 0xfff8 }, 0, "mov.l", "r32l", "abs16"),
		new OpInfo(new ushort[] { 0x0100, 0x6ba0 }, new ushort[] { 0xffff, 0xfff8 }, 0, "mov.l", "r32l", "abs32"),
		new OpInfo(new ushort[] { 0x0100, 0x6d00 }, new ushort[] { 0xffff, 0xff88 }, 0, "mov.l", "r32ph", "r32l"),
		new OpInfo(new ushort[] { 0x0100, 0x6d80 }, new ushort[] { 0xffff, 0xff88 }, 0, "mov.l", "r32l", "pr32h"),
		new OpInfo(new ushort[] { 0x0100, 0x6f00 }, new ushort[] { 0xffff, 0xff88 }, 0, "mov.l", "r32d16h", "r32l"),
		new OpInfo(new ushort[] { 0x0100, 0x6f80 }, new ushort[] { 0xffff, 0xff88 }, 0, "mov.l", "r32l", "r32d16h"),
		new OpInfo(new ushort[] { 0x0100, 0x7800, 0x6b20 }, new ushort[] { 0xffff, 0xff0f, 0xfff8 }, 0, "mov.l", "r32d32hh", "r32l"),
		new OpInfo(new ushort[] { 0x0100, 0x7800, 0x6ba0 }, new ushort[] { 0xffff, 0xff0f, 0xfff8 }, 0, "mov.l", "r32l", "r32d32hh"),
		new OpInfo(new ushort[] { 0x0140, 0x6900 }, new ushort[] { 0xffff, 0xff8f }, 0, "ldc.w", "r32ih", "ccr"),
		new OpInfo(new ushort[] { 0x0140, 0x6980 }, new ushort[] { 0xffff, 0xff8f }, 0, "stc.w", "ccr", "r32ih"),
		new OpInfo(new ushort[] { 0x0140, 0x6b00 }, new ushort[] { 0xffff, 0xffff }, 0, "ldc.w", "abs16", "ccr"),
		new OpInfo(new ushort[] { 0x0140, 0x6b20 }, new ushort[] { 0xffff, 0xffff }, 0, "ldc.w", "abs32", "ccr"),
		new OpInfo(new ushort[] { 0x0140, 0x6b80 }, new ushort[] { 0xffff, 0xffff }, 0, "stc.w", "ccr", "abs16"),
		new OpInfo(new ushort[] { 0x0140, 0x6ba0 }, new ushort[] { 0xffff, 0xffff }, 0, "stc.w", "ccr", "abs32"),
		new OpInfo(new ushort[] { 0x0140, 0x6d00 }, new ushort[] { 0xffff, 0xff8f }, 0, "ldc.w", "r32ph", "ccr"),
		new OpInfo(new ushort[] { 0x0140, 0x6d80 }, new ushort[] { 0xffff, 0xff8f }, 0, "stc.w", "ccr", "pr32h"),
		new OpInfo(new ushort[] { 0x0140, 0x6f00 }, new ushort[] { 0xffff, 0xff8f }, 0, "ldc.w", "r32d16h", "ccr"),
		new OpInfo(new ushort[] { 0x0140, 0x6f80 }, new ushort[] { 0xffff, 0xff8f }, 0, "stc.w", "ccr", "r32d16h"),
		new OpInfo(new ushort[] { 0x0140, 0x7800, 0x6b20 }, new ushort[] { 0xffff, 0xff8f, 0xffff }, 0, "ldc.w", "r32d32hh", "ccr"),
		new OpInfo(new ushort[] { 0x0140, 0x7880, 0x6ba0 }, new ushort[] { 0xffff, 0xff8f, 0xffff }, 0, "stc.w", "ccr", "r32d32hh"),
		new OpInfo(new ushort[] { 0x0180 }, new ushort[] { 0xffff }, 0, "sleep", "-", "-"),
		new OpInfo(new ushort[] { 0x01c0, 0x5000 }, new ushort[] { 0xffff, 0xff00 }, 0, "mulxs.b", "r8h", "r16l"),
		new OpInfo(new ushort[] { 0x01c0, 0x5200 }, new ushort[] { 0xffff, 0xff08 }, 0, "mulxs.w", "r16h", "r32l"),
		new OpInfo(new ushort[] { 0x01d0, 0x5100 }, new ushort[] { 0xffff, 0xff00 }, 0, "divxs.b", "r8h", "r16l"),
		new OpInfo(new ushort[] { 0x01d0, 0x5300 }, new ushort[] { 0xffff, 0xff08 }, 0, "divxs.w", "r16h", "r32l"),
		new OpInfo(new ushort[] { 0x01f0, 0x6400 }, new ushort[] { 0xffff, 0xff88 }, 0, "or.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x01f0, 0x6500 }, new ushort[] { 0xffff, 0xff88 }, 0, "xor.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x01f0, 0x6600 }, new ushort[] { 0xffff, 0xff88 }, 0, "and.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x0200 }, new ushort[] { 0xfff0 }, 0, "stc", "ccr", "r8l"),
		new OpInfo(new ushort[] { 0x0300 }, new ushort[] { 0xfff0 }, 0, "ldc", "r8l", "ccr"),
		new OpInfo(new ushort[] { 0x0400 }, new ushort[] { 0xff00 }, 0, "orc", "imm8", "ccr"),
		new OpInfo(new ushort[] { 0x0500 }, new ushort[] { 0xff00 }, 0, "xorc", "imm8", "ccr"),
		new OpInfo(new ushort[] { 0x0600 }, new ushort[] { 0xff00 }, 0, "andc", "imm8", "ccr"),
		new OpInfo(new ushort[] { 0x0700 }, new ushort[] { 0xff00 }, 0, "ldc", "imm8", "ccr"),
		new OpInfo(new ushort[] { 0x0800 }, new ushort[] { 0xff00 }, 0, "add.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x0900 }, new ushort[] { 0xff00 }, 0, "add.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x0a00 }, new ushort[] { 0xfff0 }, 0, "inc.b", "one", "r8l"),
		new OpInfo(new ushort[] { 0x0a80 }, new ushort[] { 0xff88 }, 0, "add.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x0b00 }, new ushort[] { 0xfff8 }, 0, "adds.l", "one", "r32l"),
		new OpInfo(new ushort[] { 0x0b50 }, new ushort[] { 0xfff0 }, 0, "inc.w", "one", "r16l"),
		new OpInfo(new ushort[] { 0x0b70 }, new ushort[] { 0xfff8 }, 0, "inc.l", "one", "r32l"),
		new OpInfo(new ushort[] { 0x0b80 }, new ushort[] { 0xfff8 }, 0, "adds.l", "two", "r32l"),
		new OpInfo(new ushort[] { 0x0b90 }, new ushort[] { 0xfff8 }, 0, "adds.l", "four", "r32l"),
		new OpInfo(new ushort[] { 0x0bd0 }, new ushort[] { 0xfff0 }, 0, "inc.w", "two", "r16l"),
		new OpInfo(new ushort[] { 0x0bf0 }, new ushort[] { 0xfff8 }, 0, "inc.l", "two", "r32l"),
		new OpInfo(new ushort[] { 0x0c00 }, new ushort[] { 0xff00 }, 0, "mov.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x0d00 }, new ushort[] { 0xff00 }, 0, "mov.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x0e00 }, new ushort[] { 0xff00 }, 0, "addx.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x0f00 }, new ushort[] { 0xfff0 }, 0, "daa.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x0f80 }, new ushort[] { 0xff88 }, 0, "mov.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x1000 }, new ushort[] { 0xfff0 }, 0, "shll.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1010 }, new ushort[] { 0xfff0 }, 0, "shll.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x1030 }, new ushort[] { 0xfff8 }, 0, "shll.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1080 }, new ushort[] { 0xfff0 }, 0, "shal.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1090 }, new ushort[] { 0xfff0 }, 0, "shal.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x10b0 }, new ushort[] { 0xfff8 }, 0, "shal.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1100 }, new ushort[] { 0xfff0 }, 0, "shlr.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1110 }, new ushort[] { 0xfff0 }, 0, "shlr.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x1130 }, new ushort[] { 0xfff8 }, 0, "shlr.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1180 }, new ushort[] { 0xfff0 }, 0, "shar.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1190 }, new ushort[] { 0xfff0 }, 0, "shar.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x11b0 }, new ushort[] { 0xfff8 }, 0, "shar.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1200 }, new ushort[] { 0xfff0 }, 0, "rotxl.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1210 }, new ushort[] { 0xfff0 }, 0, "rotxl.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x1230 }, new ushort[] { 0xfff8 }, 0, "rotxl.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1280 }, new ushort[] { 0xfff0 }, 0, "rotl.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1290 }, new ushort[] { 0xfff0 }, 0, "rotl.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x12b0 }, new ushort[] { 0xfff8 }, 0, "rotl.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1300 }, new ushort[] { 0xfff0 }, 0, "rotxr.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1310 }, new ushort[] { 0xfff0 }, 0, "rotxr.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x1330 }, new ushort[] { 0xfff8 }, 0, "rotxr.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1380 }, new ushort[] { 0xfff0 }, 0, "rotr.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1390 }, new ushort[] { 0xfff0 }, 0, "rotr.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x13b0 }, new ushort[] { 0xfff8 }, 0, "rotr.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1400 }, new ushort[] { 0xff00 }, 0, "or.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x1500 }, new ushort[] { 0xff00 }, 0, "xor.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x1600 }, new ushort[] { 0xff00 }, 0, "and.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x1700 }, new ushort[] { 0xfff0 }, 0, "not.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1710 }, new ushort[] { 0xfff0 }, 0, "not.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x1730 }, new ushort[] { 0xfff8 }, 0, "not.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1750 }, new ushort[] { 0xfff0 }, 0, "extu.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x1770 }, new ushort[] { 0xfff8 }, 0, "extu.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1780 }, new ushort[] { 0xfff0 }, 0, "neg.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1790 }, new ushort[] { 0xfff0 }, 0, "neg.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x17b0 }, new ushort[] { 0xfff8 }, 0, "neg.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x17d0 }, new ushort[] { 0xfff0 }, 0, "exts.w", "r16l", "-"),
		new OpInfo(new ushort[] { 0x17f0 }, new ushort[] { 0xfff8 }, 0, "exts.l", "r32l", "-"),
		new OpInfo(new ushort[] { 0x1800 }, new ushort[] { 0xff00 }, 0, "sub.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x1900 }, new ushort[] { 0xff00 }, 0, "sub.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x1a00 }, new ushort[] { 0xfff0 }, 0, "dec.b", "one", "r8l"),
		new OpInfo(new ushort[] { 0x1a80 }, new ushort[] { 0xff88 }, 0, "sub.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x1b00 }, new ushort[] { 0xfff8 }, 0, "subs.l", "one", "r32l"),
		new OpInfo(new ushort[] { 0x1b50 }, new ushort[] { 0xfff0 }, 0, "dec.w", "one", "r16l"),
		new OpInfo(new ushort[] { 0x1b70 }, new ushort[] { 0xfff8 }, 0, "dec.l", "one", "r32l"),
		new OpInfo(new ushort[] { 0x1b80 }, new ushort[] { 0xfff8 }, 0, "subs.l", "two", "r32l"),
		new OpInfo(new ushort[] { 0x1b90 }, new ushort[] { 0xfff8 }, 0, "subs.l", "four", "r32l"),
		new OpInfo(new ushort[] { 0x1bd0 }, new ushort[] { 0xfff0 }, 0, "dec.w", "two", "r16l"),
		new OpInfo(new ushort[] { 0x1bf0 }, new ushort[] { 0xfff8 }, 0, "dec.l", "two", "r32l"),
		new OpInfo(new ushort[] { 0x1c00 }, new ushort[] { 0xff00 }, 0, "cmp.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x1d00 }, new ushort[] { 0xff00 }, 0, "cmp.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x1e00 }, new ushort[] { 0xff00 }, 0, "subx.b", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x1f00 }, new ushort[] { 0xfff0 }, 0, "das.b", "r8l", "-"),
		new OpInfo(new ushort[] { 0x1f80 }, new ushort[] { 0xff88 }, 0, "cmp.l", "r32h", "r32l"),
		new OpInfo(new ushort[] { 0x2000 }, new ushort[] { 0xf000 }, 0, "mov.b", "abs8", "r8u"),
		new OpInfo(new ushort[] { 0x3000 }, new ushort[] { 0xf000 }, 0, "mov.b", "r8u", "abs8"),
		new OpInfo(new ushort[] { 0x4000 }, new ushort[] { 0xff00 }, 0, "bt", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4100 }, new ushort[] { 0xff00 }, 0, "bf", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4200 }, new ushort[] { 0xff00 }, 0, "bhi", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4300 }, new ushort[] { 0xff00 }, 0, "bls", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4400 }, new ushort[] { 0xff00 }, 0, "bcc", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4500 }, new ushort[] { 0xff00 }, 0, "bcs", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4600 }, new ushort[] { 0xff00 }, 0, "bne", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4700 }, new ushort[] { 0xff00 }, 0, "beq", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4800 }, new ushort[] { 0xff00 }, 0, "bvc", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4900 }, new ushort[] { 0xff00 }, 0, "bvs", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4a00 }, new ushort[] { 0xff00 }, 0, "bpl", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4b00 }, new ushort[] { 0xff00 }, 0, "bmi", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4c00 }, new ushort[] { 0xff00 }, 0, "bge", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4d00 }, new ushort[] { 0xff00 }, 0, "blt", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4e00 }, new ushort[] { 0xff00 }, 0, "bgt", "rel8", "-"),
		new OpInfo(new ushort[] { 0x4f00 }, new ushort[] { 0xff00 }, 0, "ble", "rel8", "-"),
		new OpInfo(new ushort[] { 0x5000 }, new ushort[] { 0xff00 }, 0, "mulxu.b", "r8h", "r16l"),
		new OpInfo(new ushort[] { 0x5100 }, new ushort[] { 0xff00 }, 0, "divxu.b", "r8h", "r16l"),
		new OpInfo(new ushort[] { 0x5200 }, new ushort[] { 0xff08 }, 0, "mulxu.w", "r16h", "r32l"),
		new OpInfo(new ushort[] { 0x5300 }, new ushort[] { 0xff08 }, 0, "divxu.w", "r16h", "r32l"),
		new OpInfo(new ushort[] { 0x5470 }, new ushort[] { 0xffff }, 0, "rts", "-", "-"),
		new OpInfo(new ushort[] { 0x5500 }, new ushort[] { 0xff00 }, 0, "bsr", "rel8", "-"),
		new OpInfo(new ushort[] { 0x5670 }, new ushort[] { 0xffff }, 0, "rte", "-", "-"),
		new OpInfo(new ushort[] { 0x5700 }, new ushort[] { 0xffcf }, 0, "trapa", "imm2", "-"),
		new OpInfo(new ushort[] { 0x5800 }, new ushort[] { 0xffff }, 0, "bt", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5810 }, new ushort[] { 0xffff }, 0, "bf", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5820 }, new ushort[] { 0xffff }, 0, "bhi", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5830 }, new ushort[] { 0xffff }, 0, "bls", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5840 }, new ushort[] { 0xffff }, 0, "bcc", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5850 }, new ushort[] { 0xffff }, 0, "bcs", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5860 }, new ushort[] { 0xffff }, 0, "bne", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5870 }, new ushort[] { 0xffff }, 0, "beq", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5880 }, new ushort[] { 0xffff }, 0, "bvc", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5890 }, new ushort[] { 0xffff }, 0, "bvs", "rel16", "-"),
		new OpInfo(new ushort[] { 0x58a0 }, new ushort[] { 0xffff }, 0, "bpl", "rel16", "-"),
		new OpInfo(new ushort[] { 0x58b0 }, new ushort[] { 0xffff }, 0, "bmi", "rel16", "-"),
		new OpInfo(new ushort[] { 0x58c0 }, new ushort[] { 0xffff }, 0, "bge", "rel16", "-"),
		new OpInfo(new ushort[] { 0x58d0 }, new ushort[] { 0xffff }, 0, "blt", "rel16", "-"),
		new OpInfo(new ushort[] { 0x58e0 }, new ushort[] { 0xffff }, 0, "bgt", "rel16", "-"),
		new OpInfo(new ushort[] { 0x58f0 }, new ushort[] { 0xffff }, 0, "ble", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5900 }, new ushort[] { 0xff8f }, 0, "jmp", "r32h", "-"),
		new OpInfo(new ushort[] { 0x5a00 }, new ushort[] { 0xff00 }, 0, "jmp", "abs24e", "-"),
		new OpInfo(new ushort[] { 0x5b00 }, new ushort[] { 0xff00 }, 0, "jmp", "abs8i", "-"),
		new OpInfo(new ushort[] { 0x5c00 }, new ushort[] { 0xffff }, 0, "bsr", "rel16", "-"),
		new OpInfo(new ushort[] { 0x5d00 }, new ushort[] { 0xff8f }, 0, "jsr", "r32h", "-"),
		new OpInfo(new ushort[] { 0x5e00 }, new ushort[] { 0xff00 }, 0, "jsr", "abs24e", "-"),
		new OpInfo(new ushort[] { 0x5f00 }, new ushort[] { 0xff00 }, 0, "jsr", "abs8i", "-"),
		new OpInfo(new ushort[] { 0x6000 }, new ushort[] { 0xff00 }, 0, "bset", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x6100 }, new ushort[] { 0xff00 }, 0, "bnot", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x6200 }, new ushort[] { 0xff00 }, 0, "bclr", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x6300 }, new ushort[] { 0xff00 }, 0, "btst", "r8h", "r8l"),
		new OpInfo(new ushort[] { 0x6400 }, new ushort[] { 0xff00 }, 0, "or.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x6500 }, new ushort[] { 0xff00 }, 0, "xor.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x6600 }, new ushort[] { 0xff00 }, 0, "and.w", "r16h", "r16l"),
		new OpInfo(new ushort[] { 0x6700 }, new ushort[] { 0xff80 }, 0, "bst", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x6780 }, new ushort[] { 0xff80 }, 0, "bist", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x6800 }, new ushort[] { 0xff80 }, 0, "mov.b", "r32ih", "r8l"),
		new OpInfo(new ushort[] { 0x6880 }, new ushort[] { 0xff80 }, 0, "mov.b", "r8l", "r32ih"),
		new OpInfo(new ushort[] { 0x6900 }, new ushort[] { 0xff80 }, 0, "mov.w", "r32ih", "r16l"),
		new OpInfo(new ushort[] { 0x6980 }, new ushort[] { 0xff80 }, 0, "mov.w", "r16l", "r32ih"),
		new OpInfo(new ushort[] { 0x6a00 }, new ushort[] { 0xfff0 }, 0, "mov.b", "abs16", "r8l"),
		new OpInfo(new ushort[] { 0x6a20 }, new ushort[] { 0xfff0 }, 0, "mov.b", "abs32", "r8l"),
		new OpInfo(new ushort[] { 0x6a40 }, new ushort[] { 0xfff0 }, 0, "movfpe", "abs16", "r8l"),
		new OpInfo(new ushort[] { 0x6a80 }, new ushort[] { 0xfff0 }, 0, "mov.b", "r8l", "abs16"),
		new OpInfo(new ushort[] { 0x6aa0 }, new ushort[] { 0xfff0 }, 0, "mov.b", "r8l", "abs32"),
		new OpInfo(new ushort[] { 0x6ac0 }, new ushort[] { 0xfff0 }, 0, "movtpe", "r8l", "abs16"),
		new OpInfo(new ushort[] { 0x6b00 }, new ushort[] { 0xfff0 }, 0, "mov.w", "abs16", "r16l"),
		new OpInfo(new ushort[] { 0x6b20 }, new ushort[] { 0xfff0 }, 0, "mov.w", "abs32", "r16l"),
		new OpInfo(new ushort[] { 0x6b80 }, new ushort[] { 0xfff0 }, 0, "mov.w", "r16l", "abs16"),
		new OpInfo(new ushort[] { 0x6ba0 }, new ushort[] { 0xfff0 }, 0, "mov.w", "r16l", "abs32"),
		new OpInfo(new ushort[] { 0x6c00 }, new ushort[] { 0xff80 }, 0, "mov.b", "r32ph", "r8l"),
		new OpInfo(new ushort[] { 0x6c80 }, new ushort[] { 0xff80 }, 0, "mov.b", "r8l", "pr32h"),
		new OpInfo(new ushort[] { 0x6d00 }, new ushort[] { 0xff80 }, 0, "mov.w", "r32ph", "r16l"),
		new OpInfo(new ushort[] { 0x6d80 }, new ushort[] { 0xff80 }, 0, "mov.w", "r16l", "pr32h"),
		new OpInfo(new ushort[] { 0x6e00 }, new ushort[] { 0xff80 }, 0, "mov.b", "r32d16h", "r8l"),
		new OpInfo(new ushort[] { 0x6e80 }, new ushort[] { 0xff80 }, 0, "mov.b", "r8l", "r32d16h"),
		new OpInfo(new ushort[] { 0x6f00 }, new ushort[] { 0xff80 }, 0, "mov.w", "r32d16h", "r16l"),
		new OpInfo(new ushort[] { 0x6f80 }, new ushort[] { 0xff80 }, 0, "mov.w", "r16l", "r32d16h"),
		new OpInfo(new ushort[] { 0x7000 }, new ushort[] { 0xff80 }, 0, "bset", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7100 }, new ushort[] { 0xff80 }, 0, "bnot", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7200 }, new ushort[] { 0xff80 }, 0, "bclr", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7300 }, new ushort[] { 0xff80 }, 0, "btst", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7400 }, new ushort[] { 0xff80 }, 0, "bor", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7480 }, new ushort[] { 0xff80 }, 0, "bior", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7500 }, new ushort[] { 0xff80 }, 0, "bxor", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7580 }, new ushort[] { 0xff80 }, 0, "bixor", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7600 }, new ushort[] { 0xff80 }, 0, "band", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7680 }, new ushort[] { 0xff80 }, 0, "biand", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7700 }, new ushort[] { 0xff80 }, 0, "bld", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7780 }, new ushort[] { 0xff80 }, 0, "bild", "imm3", "r8l"),
		new OpInfo(new ushort[] { 0x7800, 0x6a20 }, new ushort[] { 0xff8f, 0xfff0 }, 0, "mov.b", "r32d32hh", "r8l"),
		new OpInfo(new ushort[] { 0x7800, 0x6aa0 }, new ushort[] { 0xff8f, 0xfff0 }, 0, "mov.b", "r8l", "r32d32hh"),
		new OpInfo(new ushort[] { 0x7800, 0x6b20 }, new ushort[] { 0xff8f, 0xfff0 }, 0, "mov.w", "r32d32hh", "r16l"),
		new OpInfo(new ushort[] { 0x7800, 0x6ba0 }, new ushort[] { 0xff8f, 0xfff0 }, 0, "mov.w", "r16l", "r32d32hh"),
		new OpInfo(new ushort[] { 0x7900 }, new ushort[] { 0xfff0 }, 0, "mov.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7910 }, new ushort[] { 0xfff0 }, 0, "add.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7920 }, new ushort[] { 0xfff0 }, 0, "cmp.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7930 }, new ushort[] { 0xfff0 }, 0, "sub.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7940 }, new ushort[] { 0xfff0 }, 0, "or.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7950 }, new ushort[] { 0xfff0 }, 0, "xor.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7960 }, new ushort[] { 0xfff0 }, 0, "and.w", "imm16", "r16l"),
		new OpInfo(new ushort[] { 0x7a00 }, new ushort[] { 0xfff8 }, 0, "mov.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7a10 }, new ushort[] { 0xfff8 }, 0, "add.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7a20 }, new ushort[] { 0xfff8 }, 0, "cmp.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7a30 }, new ushort[] { 0xfff8 }, 0, "sub.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7a40 }, new ushort[] { 0xfff8 }, 0, "or.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7a50 }, new ushort[] { 0xfff8 }, 0, "xor.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7a60 }, new ushort[] { 0xfff8 }, 0, "and.l", "imm32", "r32l"),
		new OpInfo(new ushort[] { 0x7b5c, 0x598f }, new ushort[] { 0xffff, 0xffff }, 0, "eepmov.b", "-", "-"),
		new OpInfo(new ushort[] { 0x7bd4, 0x598f }, new ushort[] { 0xffff, 0xffff }, 0, "eepmov.w", "-", "-"),
		new OpInfo(new ushort[] { 0x7c00, 0x6300 }, new ushort[] { 0xff8f, 0xff0f }, 0, "btst", "r8h", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7300 }, new ushort[] { 0xff8f, 0xff8f }, 0, "btst", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7400 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bor", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7480 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bior", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7500 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bxor", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7580 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bixor", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7600 }, new ushort[] { 0xff8f, 0xff8f }, 0, "band", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7680 }, new ushort[] { 0xff8f, 0xff8f }, 0, "biand", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7700 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bld", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7c00, 0x7780 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bild", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x6000 }, new ushort[] { 0xff8f, 0xff0f }, 0, "bset", "r8h", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x6100 }, new ushort[] { 0xff8f, 0xff0f }, 0, "bnot", "r8h", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x6200 }, new ushort[] { 0xff8f, 0xff0f }, 0, "bclr", "r8h", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x6700 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bst", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x6780 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bist", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x7000 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bset", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x7100 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bnot", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7d00, 0x7200 }, new ushort[] { 0xff8f, 0xff8f }, 0, "bclr", "imm3", "r32ihh"),
		new OpInfo(new ushort[] { 0x7e00, 0x6300 }, new ushort[] { 0xff00, 0xff0f }, 0, "btst", "r8h", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7300 }, new ushort[] { 0xff00, 0xff8f }, 0, "btst", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7400 }, new ushort[] { 0xff00, 0xff8f }, 0, "bor", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7480 }, new ushort[] { 0xff00, 0xff8f }, 0, "bior", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7500 }, new ushort[] { 0xff00, 0xff8f }, 0, "bxor", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7580 }, new ushort[] { 0xff00, 0xff8f }, 0, "bixor", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7600 }, new ushort[] { 0xff00, 0xff8f }, 0, "band", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7680 }, new ushort[] { 0xff00, 0xff8f }, 0, "biand", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7700 }, new ushort[] { 0xff00, 0xff8f }, 0, "bld", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7e00, 0x7780 }, new ushort[] { 0xff00, 0xff8f }, 0, "bild", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x6000 }, new ushort[] { 0xff00, 0xff0f }, 0, "bset", "r8h", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x6100 }, new ushort[] { 0xff00, 0xff0f }, 0, "bnot", "r8h", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x6200 }, new ushort[] { 0xff00, 0xff0f }, 0, "bclr", "r8h", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x6700 }, new ushort[] { 0xff00, 0xff8f }, 0, "bst", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x6780 }, new ushort[] { 0xff00, 0xff8f }, 0, "bist", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x7000 }, new ushort[] { 0xff00, 0xff8f }, 0, "bset", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x7100 }, new ushort[] { 0xff00, 0xff8f }, 0, "bnot", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x7f00, 0x7200 }, new ushort[] { 0xff00, 0xff8f }, 0, "bclr", "imm3", "abs8"),
		new OpInfo(new ushort[] { 0x8000 }, new ushort[] { 0xf000 }, 0, "add.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0x9000 }, new ushort[] { 0xf000 }, 0, "addx.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0xa000 }, new ushort[] { 0xf000 }, 0, "cmp.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0xb000 }, new ushort[] { 0xf000 }, 0, "subx.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0xc000 }, new ushort[] { 0xf000 }, 0, "or.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0xd000 }, new ushort[] { 0xf000 }, 0, "xor.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0xe000 }, new ushort[] { 0xf000 }, 0, "and.b", "imm8", "r8u"),
		new OpInfo(new ushort[] { 0xf000 }, new ushort[] { 0xf000 }, 0, "mov.b", "imm8", "r8u"),
	};

	private void Dispatch(int i)
	{
		switch (i)
		{
			case 0: op_0_nop(); break;
			case 1: op_1_mov_l_r32ih_r32l(); break;
			case 2: op_2_mov_l_r32l_r32ih(); break;
			case 3: op_3_mov_l_abs16_r32l(); break;
			case 4: op_4_mov_l_abs32_r32l(); break;
			case 5: op_5_mov_l_r32l_abs16(); break;
			case 6: op_6_mov_l_r32l_abs32(); break;
			case 7: op_7_mov_l_r32ph_r32l(); break;
			case 8: op_8_mov_l_r32l_pr32h(); break;
			case 9: op_9_mov_l_r32d16h_r32l(); break;
			case 10: op_10_mov_l_r32l_r32d16h(); break;
			case 11: op_11_mov_l_r32d32hh_r32l(); break;
			case 12: op_12_mov_l_r32l_r32d32hh(); break;
			case 13: op_13_ldc_w_r32ih_ccr(); break;
			case 14: op_14_stc_w_ccr_r32ih(); break;
			case 15: op_15_ldc_w_abs16_ccr(); break;
			case 16: op_16_ldc_w_abs32_ccr(); break;
			case 17: op_17_stc_w_ccr_abs16(); break;
			case 18: op_18_stc_w_ccr_abs32(); break;
			case 19: op_19_ldc_w_r32ph_ccr(); break;
			case 20: op_20_stc_w_ccr_pr32h(); break;
			case 21: op_21_ldc_w_r32d16h_ccr(); break;
			case 22: op_22_stc_w_ccr_r32d16h(); break;
			case 23: op_23_ldc_w_r32d32hh_ccr(); break;
			case 24: op_24_stc_w_ccr_r32d32hh(); break;
			case 25: op_25_sleep(); break;
			case 26: op_26_mulxs_b_r8h_r16l(); break;
			case 27: op_27_mulxs_w_r16h_r32l(); break;
			case 28: op_28_divxs_b_r8h_r16l(); break;
			case 29: op_29_divxs_w_r16h_r32l(); break;
			case 30: op_30_or_l_r32h_r32l(); break;
			case 31: op_31_xor_l_r32h_r32l(); break;
			case 32: op_32_and_l_r32h_r32l(); break;
			case 33: op_33_stc_ccr_r8l(); break;
			case 34: op_34_ldc_r8l_ccr(); break;
			case 35: op_35_orc_imm8_ccr(); break;
			case 36: op_36_xorc_imm8_ccr(); break;
			case 37: op_37_andc_imm8_ccr(); break;
			case 38: op_38_ldc_imm8_ccr(); break;
			case 39: op_39_add_b_r8h_r8l(); break;
			case 40: op_40_add_w_r16h_r16l(); break;
			case 41: op_41_inc_b_one_r8l(); break;
			case 42: op_42_add_l_r32h_r32l(); break;
			case 43: op_43_adds_l_one_r32l(); break;
			case 44: op_44_inc_w_one_r16l(); break;
			case 45: op_45_inc_l_one_r32l(); break;
			case 46: op_46_adds_l_two_r32l(); break;
			case 47: op_47_adds_l_four_r32l(); break;
			case 48: op_48_inc_w_two_r16l(); break;
			case 49: op_49_inc_l_two_r32l(); break;
			case 50: op_50_mov_b_r8h_r8l(); break;
			case 51: op_51_mov_w_r16h_r16l(); break;
			case 52: op_52_addx_b_r8h_r8l(); break;
			case 53: op_53_daa_b_r8l(); break;
			case 54: op_54_mov_l_r32h_r32l(); break;
			case 55: op_55_shll_b_r8l(); break;
			case 56: op_56_shll_w_r16l(); break;
			case 57: op_57_shll_l_r32l(); break;
			case 58: op_58_shal_b_r8l(); break;
			case 59: op_59_shal_w_r16l(); break;
			case 60: op_60_shal_l_r32l(); break;
			case 61: op_61_shlr_b_r8l(); break;
			case 62: op_62_shlr_w_r16l(); break;
			case 63: op_63_shlr_l_r32l(); break;
			case 64: op_64_shar_b_r8l(); break;
			case 65: op_65_shar_w_r16l(); break;
			case 66: op_66_shar_l_r32l(); break;
			case 67: op_67_rotxl_b_r8l(); break;
			case 68: op_68_rotxl_w_r16l(); break;
			case 69: op_69_rotxl_l_r32l(); break;
			case 70: op_70_rotl_b_r8l(); break;
			case 71: op_71_rotl_w_r16l(); break;
			case 72: op_72_rotl_l_r32l(); break;
			case 73: op_73_rotxr_b_r8l(); break;
			case 74: op_74_rotxr_w_r16l(); break;
			case 75: op_75_rotxr_l_r32l(); break;
			case 76: op_76_rotr_b_r8l(); break;
			case 77: op_77_rotr_w_r16l(); break;
			case 78: op_78_rotr_l_r32l(); break;
			case 79: op_79_or_b_r8h_r8l(); break;
			case 80: op_80_xor_b_r8h_r8l(); break;
			case 81: op_81_and_b_r8h_r8l(); break;
			case 82: op_82_not_b_r8l(); break;
			case 83: op_83_not_w_r16l(); break;
			case 84: op_84_not_l_r32l(); break;
			case 85: op_85_extu_w_r16l(); break;
			case 86: op_86_extu_l_r32l(); break;
			case 87: op_87_neg_b_r8l(); break;
			case 88: op_88_neg_w_r16l(); break;
			case 89: op_89_neg_l_r32l(); break;
			case 90: op_90_exts_w_r16l(); break;
			case 91: op_91_exts_l_r32l(); break;
			case 92: op_92_sub_b_r8h_r8l(); break;
			case 93: op_93_sub_w_r16h_r16l(); break;
			case 94: op_94_dec_b_one_r8l(); break;
			case 95: op_95_sub_l_r32h_r32l(); break;
			case 96: op_96_subs_l_one_r32l(); break;
			case 97: op_97_dec_w_one_r16l(); break;
			case 98: op_98_dec_l_one_r32l(); break;
			case 99: op_99_subs_l_two_r32l(); break;
			case 100: op_100_subs_l_four_r32l(); break;
			case 101: op_101_dec_w_two_r16l(); break;
			case 102: op_102_dec_l_two_r32l(); break;
			case 103: op_103_cmp_b_r8h_r8l(); break;
			case 104: op_104_cmp_w_r16h_r16l(); break;
			case 105: op_105_subx_b_r8h_r8l(); break;
			case 106: op_106_das_b_r8l(); break;
			case 107: op_107_cmp_l_r32h_r32l(); break;
			case 108: op_108_mov_b_abs8_r8u(); break;
			case 109: op_109_mov_b_r8u_abs8(); break;
			case 110: op_110_bt_rel8(); break;
			case 111: op_111_bf_rel8(); break;
			case 112: op_112_bhi_rel8(); break;
			case 113: op_113_bls_rel8(); break;
			case 114: op_114_bcc_rel8(); break;
			case 115: op_115_bcs_rel8(); break;
			case 116: op_116_bne_rel8(); break;
			case 117: op_117_beq_rel8(); break;
			case 118: op_118_bvc_rel8(); break;
			case 119: op_119_bvs_rel8(); break;
			case 120: op_120_bpl_rel8(); break;
			case 121: op_121_bmi_rel8(); break;
			case 122: op_122_bge_rel8(); break;
			case 123: op_123_blt_rel8(); break;
			case 124: op_124_bgt_rel8(); break;
			case 125: op_125_ble_rel8(); break;
			case 126: op_126_mulxu_b_r8h_r16l(); break;
			case 127: op_127_divxu_b_r8h_r16l(); break;
			case 128: op_128_mulxu_w_r16h_r32l(); break;
			case 129: op_129_divxu_w_r16h_r32l(); break;
			case 130: op_130_rts(); break;
			case 131: op_131_bsr_rel8(); break;
			case 132: op_132_rte(); break;
			case 133: op_133_trapa_imm2(); break;
			case 134: op_134_bt_rel16(); break;
			case 135: op_135_bf_rel16(); break;
			case 136: op_136_bhi_rel16(); break;
			case 137: op_137_bls_rel16(); break;
			case 138: op_138_bcc_rel16(); break;
			case 139: op_139_bcs_rel16(); break;
			case 140: op_140_bne_rel16(); break;
			case 141: op_141_beq_rel16(); break;
			case 142: op_142_bvc_rel16(); break;
			case 143: op_143_bvs_rel16(); break;
			case 144: op_144_bpl_rel16(); break;
			case 145: op_145_bmi_rel16(); break;
			case 146: op_146_bge_rel16(); break;
			case 147: op_147_blt_rel16(); break;
			case 148: op_148_bgt_rel16(); break;
			case 149: op_149_ble_rel16(); break;
			case 150: op_150_jmp_r32h(); break;
			case 151: op_151_jmp_abs24e(); break;
			case 152: op_152_jmp_abs8i(); break;
			case 153: op_153_bsr_rel16(); break;
			case 154: op_154_jsr_r32h(); break;
			case 155: op_155_jsr_abs24e(); break;
			case 156: op_156_jsr_abs8i(); break;
			case 157: op_157_bset_r8h_r8l(); break;
			case 158: op_158_bnot_r8h_r8l(); break;
			case 159: op_159_bclr_r8h_r8l(); break;
			case 160: op_160_btst_r8h_r8l(); break;
			case 161: op_161_or_w_r16h_r16l(); break;
			case 162: op_162_xor_w_r16h_r16l(); break;
			case 163: op_163_and_w_r16h_r16l(); break;
			case 164: op_164_bst_imm3_r8l(); break;
			case 165: op_165_bist_imm3_r8l(); break;
			case 166: op_166_mov_b_r32ih_r8l(); break;
			case 167: op_167_mov_b_r8l_r32ih(); break;
			case 168: op_168_mov_w_r32ih_r16l(); break;
			case 169: op_169_mov_w_r16l_r32ih(); break;
			case 170: op_170_mov_b_abs16_r8l(); break;
			case 171: op_171_mov_b_abs32_r8l(); break;
			case 172: op_172_movfpe_abs16_r8l(); break;
			case 173: op_173_mov_b_r8l_abs16(); break;
			case 174: op_174_mov_b_r8l_abs32(); break;
			case 175: op_175_movtpe_r8l_abs16(); break;
			case 176: op_176_mov_w_abs16_r16l(); break;
			case 177: op_177_mov_w_abs32_r16l(); break;
			case 178: op_178_mov_w_r16l_abs16(); break;
			case 179: op_179_mov_w_r16l_abs32(); break;
			case 180: op_180_mov_b_r32ph_r8l(); break;
			case 181: op_181_mov_b_r8l_pr32h(); break;
			case 182: op_182_mov_w_r32ph_r16l(); break;
			case 183: op_183_mov_w_r16l_pr32h(); break;
			case 184: op_184_mov_b_r32d16h_r8l(); break;
			case 185: op_185_mov_b_r8l_r32d16h(); break;
			case 186: op_186_mov_w_r32d16h_r16l(); break;
			case 187: op_187_mov_w_r16l_r32d16h(); break;
			case 188: op_188_bset_imm3_r8l(); break;
			case 189: op_189_bnot_imm3_r8l(); break;
			case 190: op_190_bclr_imm3_r8l(); break;
			case 191: op_191_btst_imm3_r8l(); break;
			case 192: op_192_bor_imm3_r8l(); break;
			case 193: op_193_bior_imm3_r8l(); break;
			case 194: op_194_bxor_imm3_r8l(); break;
			case 195: op_195_bixor_imm3_r8l(); break;
			case 196: op_196_band_imm3_r8l(); break;
			case 197: op_197_biand_imm3_r8l(); break;
			case 198: op_198_bld_imm3_r8l(); break;
			case 199: op_199_bild_imm3_r8l(); break;
			case 200: op_200_mov_b_r32d32hh_r8l(); break;
			case 201: op_201_mov_b_r8l_r32d32hh(); break;
			case 202: op_202_mov_w_r32d32hh_r16l(); break;
			case 203: op_203_mov_w_r16l_r32d32hh(); break;
			case 204: op_204_mov_w_imm16_r16l(); break;
			case 205: op_205_add_w_imm16_r16l(); break;
			case 206: op_206_cmp_w_imm16_r16l(); break;
			case 207: op_207_sub_w_imm16_r16l(); break;
			case 208: op_208_or_w_imm16_r16l(); break;
			case 209: op_209_xor_w_imm16_r16l(); break;
			case 210: op_210_and_w_imm16_r16l(); break;
			case 211: op_211_mov_l_imm32_r32l(); break;
			case 212: op_212_add_l_imm32_r32l(); break;
			case 213: op_213_cmp_l_imm32_r32l(); break;
			case 214: op_214_sub_l_imm32_r32l(); break;
			case 215: op_215_or_l_imm32_r32l(); break;
			case 216: op_216_xor_l_imm32_r32l(); break;
			case 217: op_217_and_l_imm32_r32l(); break;
			case 218: op_218_eepmov_b(); break;
			case 219: op_219_eepmov_w(); break;
			case 220: op_220_btst_r8h_r32ihh(); break;
			case 221: op_221_btst_imm3_r32ihh(); break;
			case 222: op_222_bor_imm3_r32ihh(); break;
			case 223: op_223_bior_imm3_r32ihh(); break;
			case 224: op_224_bxor_imm3_r32ihh(); break;
			case 225: op_225_bixor_imm3_r32ihh(); break;
			case 226: op_226_band_imm3_r32ihh(); break;
			case 227: op_227_biand_imm3_r32ihh(); break;
			case 228: op_228_bld_imm3_r32ihh(); break;
			case 229: op_229_bild_imm3_r32ihh(); break;
			case 230: op_230_bset_r8h_r32ihh(); break;
			case 231: op_231_bnot_r8h_r32ihh(); break;
			case 232: op_232_bclr_r8h_r32ihh(); break;
			case 233: op_233_bst_imm3_r32ihh(); break;
			case 234: op_234_bist_imm3_r32ihh(); break;
			case 235: op_235_bset_imm3_r32ihh(); break;
			case 236: op_236_bnot_imm3_r32ihh(); break;
			case 237: op_237_bclr_imm3_r32ihh(); break;
			case 238: op_238_btst_r8h_abs8(); break;
			case 239: op_239_btst_imm3_abs8(); break;
			case 240: op_240_bor_imm3_abs8(); break;
			case 241: op_241_bior_imm3_abs8(); break;
			case 242: op_242_bxor_imm3_abs8(); break;
			case 243: op_243_bixor_imm3_abs8(); break;
			case 244: op_244_band_imm3_abs8(); break;
			case 245: op_245_biand_imm3_abs8(); break;
			case 246: op_246_bld_imm3_abs8(); break;
			case 247: op_247_bild_imm3_abs8(); break;
			case 248: op_248_bset_r8h_abs8(); break;
			case 249: op_249_bnot_r8h_abs8(); break;
			case 250: op_250_bclr_r8h_abs8(); break;
			case 251: op_251_bst_imm3_abs8(); break;
			case 252: op_252_bist_imm3_abs8(); break;
			case 253: op_253_bset_imm3_abs8(); break;
			case 254: op_254_bnot_imm3_abs8(); break;
			case 255: op_255_bclr_imm3_abs8(); break;
			case 256: op_256_add_b_imm8_r8u(); break;
			case 257: op_257_addx_b_imm8_r8u(); break;
			case 258: op_258_cmp_b_imm8_r8u(); break;
			case 259: op_259_subx_b_imm8_r8u(); break;
			case 260: op_260_or_b_imm8_r8u(); break;
			case 261: op_261_xor_b_imm8_r8u(); break;
			case 262: op_262_and_b_imm8_r8u(); break;
			case 263: op_263_mov_b_imm8_r8u(); break;
		}
	}
}
