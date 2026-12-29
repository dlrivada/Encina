```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.23 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    397.2 ns |     4.42 ns |   2.93 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    856.1 ns |     4.67 ns |   3.09 ns |  2.16 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,907.9 ns |    23.55 ns |  15.58 ns |  4.80 |    0.05 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    824.8 ns |     4.94 ns |   3.27 ns |  2.08 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  4,588.5 ns |    55.03 ns |  36.40 ns | 11.55 |    0.12 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,585.6 ns |     8.98 ns |   5.35 ns |  3.99 |    0.03 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  5,653.7 ns |    65.69 ns |  43.45 ns | 14.23 |    0.14 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 16,877.4 ns |    66.25 ns |  34.65 ns | 42.49 |    0.31 | 0.4578 |      - |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 30,501.1 ns |   219.42 ns | 145.13 ns | 76.79 |    0.64 | 1.2207 |      - |   20880 B |      186.43 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    379.1 ns |    28.82 ns |   1.58 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    837.6 ns |    57.88 ns |   3.17 ns |  2.21 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,890.4 ns | 1,128.36 ns |  61.85 ns |  4.99 |    0.14 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    837.0 ns |    68.13 ns |   3.73 ns |  2.21 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  4,394.9 ns |   837.44 ns |  45.90 ns | 11.59 |    0.11 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,614.6 ns |   155.70 ns |   8.53 ns |  4.26 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  5,555.6 ns |   869.68 ns |  47.67 ns | 14.65 |    0.12 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 16,894.3 ns | 2,369.07 ns | 129.86 ns | 44.56 |    0.34 | 0.4578 |      - |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 30,401.8 ns | 1,847.06 ns | 101.24 ns | 80.19 |    0.37 | 1.2207 |      - |   20880 B |      186.43 |
