```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    429.5 ns |     2.36 ns |   1.56 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    875.7 ns |     8.28 ns |   5.47 ns |  2.04 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,904.2 ns |    71.24 ns |  42.40 ns |  4.43 |    0.09 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    894.0 ns |     9.56 ns |   6.32 ns |  2.08 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  4,394.6 ns |    25.67 ns |  15.27 ns | 10.23 |    0.05 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,722.9 ns |    10.64 ns |   6.33 ns |  4.01 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,991.8 ns |    40.55 ns |  21.21 ns | 11.62 |    0.06 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 14,834.8 ns |   112.25 ns |  74.25 ns | 34.54 |    0.20 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 26,819.2 ns |   176.76 ns | 116.91 ns | 62.44 |    0.34 | 1.2207 |      - |   20648 B |      184.36 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    418.6 ns |    68.72 ns |   3.77 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    910.1 ns |   190.69 ns |  10.45 ns |  2.17 |    0.03 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,957.3 ns |   464.45 ns |  25.46 ns |  4.68 |    0.06 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    894.2 ns |   346.66 ns |  19.00 ns |  2.14 |    0.04 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  4,668.8 ns |   281.38 ns |  15.42 ns | 11.15 |    0.09 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,712.3 ns |    59.88 ns |   3.28 ns |  4.09 |    0.03 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  5,129.0 ns | 1,273.95 ns |  69.83 ns | 12.25 |    0.17 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 15,152.1 ns |   539.97 ns |  29.60 ns | 36.20 |    0.29 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 27,408.3 ns | 1,022.81 ns |  56.06 ns | 65.48 |    0.53 | 1.2207 |      - |   20648 B |      184.36 |
