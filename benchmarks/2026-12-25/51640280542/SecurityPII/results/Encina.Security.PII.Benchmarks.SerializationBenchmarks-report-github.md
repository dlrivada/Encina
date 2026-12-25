```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    308.1 ns |     3.94 ns |   2.61 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    714.7 ns |     7.15 ns |   3.74 ns |  2.32 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,446.8 ns |    40.75 ns |  26.95 ns |  4.70 |    0.09 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    643.5 ns |     3.34 ns |   2.21 ns |  2.09 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,546.6 ns |    40.70 ns |  24.22 ns | 11.51 |    0.12 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,235.6 ns |    20.11 ns |  13.30 ns |  4.01 |    0.05 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  3,653.8 ns |    40.73 ns |  26.94 ns | 11.86 |    0.13 | 0.1411 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 10,608.0 ns |    86.59 ns |  57.28 ns | 34.44 |    0.33 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 19,191.3 ns |   250.48 ns | 131.01 ns | 62.30 |    0.64 | 1.2207 |      - |   20648 B |      184.36 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    290.3 ns |    71.33 ns |   3.91 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    660.8 ns |   157.88 ns |   8.65 ns |  2.28 |    0.04 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,447.8 ns |   578.67 ns |  31.72 ns |  4.99 |    0.11 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    647.2 ns |    87.63 ns |   4.80 ns |  2.23 |    0.03 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,531.1 ns | 1,471.99 ns |  80.68 ns | 12.16 |    0.28 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,235.7 ns |   164.58 ns |   9.02 ns |  4.26 |    0.06 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  3,739.5 ns |   382.35 ns |  20.96 ns | 12.88 |    0.16 | 0.1411 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 10,693.6 ns |   765.00 ns |  41.93 ns | 36.83 |    0.45 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 20,866.2 ns | 5,803.82 ns | 318.13 ns | 71.87 |    1.26 | 1.2207 |      - |   20648 B |      184.36 |
