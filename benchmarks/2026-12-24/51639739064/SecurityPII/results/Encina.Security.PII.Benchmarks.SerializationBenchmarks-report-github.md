```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    428.8 ns |   2.24 ns |   1.48 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    897.4 ns |   7.29 ns |   4.34 ns |  2.09 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,964.2 ns |  36.73 ns |  24.29 ns |  4.58 |    0.06 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    900.1 ns |   5.33 ns |   3.53 ns |  2.10 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  4,539.7 ns |  68.76 ns |  45.48 ns | 10.59 |    0.11 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,805.3 ns |  16.17 ns |  10.70 ns |  4.21 |    0.03 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  5,193.3 ns |  45.87 ns |  23.99 ns | 12.11 |    0.07 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 15,060.7 ns | 162.04 ns | 107.18 ns | 35.12 |    0.26 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 26,991.7 ns | 244.71 ns | 161.86 ns | 62.94 |    0.41 | 1.2207 |      - |   20648 B |      184.36 |
|                          |            |                |             |             |           |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    419.8 ns |  42.89 ns |   2.35 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    901.8 ns | 180.46 ns |   9.89 ns |  2.15 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,855.3 ns | 700.46 ns |  38.39 ns |  4.42 |    0.08 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    879.0 ns |  31.02 ns |   1.70 ns |  2.09 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  4,473.7 ns | 453.04 ns |  24.83 ns | 10.66 |    0.07 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,780.6 ns | 456.87 ns |  25.04 ns |  4.24 |    0.06 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  5,341.8 ns | 578.69 ns |  31.72 ns | 12.73 |    0.09 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 14,846.2 ns | 663.32 ns |  36.36 ns | 35.37 |    0.19 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 26,762.3 ns | 619.36 ns |  33.95 ns | 63.75 |    0.32 | 1.2207 |      - |   20648 B |      184.36 |
