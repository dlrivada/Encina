```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    229.5 ns |     2.40 ns |   1.43 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    476.1 ns |     3.64 ns |   1.90 ns |  2.07 |    0.01 | 0.0234 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |    991.0 ns |    23.21 ns |  15.35 ns |  4.32 |    0.07 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    477.0 ns |     5.66 ns |   3.74 ns |  2.08 |    0.02 | 0.0138 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  2,503.5 ns |   104.88 ns |  69.37 ns | 10.91 |    0.30 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |    900.2 ns |     7.29 ns |   3.81 ns |  3.92 |    0.03 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  2,937.3 ns |    18.64 ns |  11.09 ns | 12.80 |    0.09 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     |  9,265.7 ns |   197.15 ns | 117.32 ns | 40.37 |    0.54 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 16,393.9 ns |   224.15 ns | 117.24 ns | 71.43 |    0.64 | 1.2207 | 0.0305 |   20880 B |      186.43 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    227.9 ns |    18.70 ns |   1.03 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    493.4 ns |   182.04 ns |   9.98 ns |  2.17 |    0.04 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |    893.2 ns |   118.88 ns |   6.52 ns |  3.92 |    0.03 | 0.2260 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    485.7 ns |    85.88 ns |   4.71 ns |  2.13 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  2,264.9 ns |    94.12 ns |   5.16 ns |  9.94 |    0.04 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |    903.4 ns |    26.87 ns |   1.47 ns |  3.96 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  2,989.0 ns |   695.68 ns |  38.13 ns | 13.12 |    0.15 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           |  9,186.6 ns | 2,477.39 ns | 135.79 ns | 40.31 |    0.54 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 16,544.9 ns | 4,292.52 ns | 235.29 ns | 72.61 |    0.94 | 1.2207 | 0.0305 |   20880 B |      186.43 |
