```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    394.3 ns |   0.77 ns |   0.46 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    840.4 ns |  14.26 ns |   9.43 ns |  2.13 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,885.8 ns |  23.22 ns |  15.36 ns |  4.78 |    0.04 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    848.0 ns |   5.41 ns |   3.58 ns |  2.15 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  4,663.8 ns |  36.64 ns |  21.80 ns | 11.83 |    0.05 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,608.4 ns |   7.23 ns |   4.30 ns |  4.08 |    0.01 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,711.6 ns |  22.21 ns |  14.69 ns | 11.95 |    0.04 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,921.4 ns | 142.03 ns |  93.94 ns | 35.30 |    0.23 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 24,749.8 ns | 180.50 ns | 119.39 ns | 62.77 |    0.30 | 1.2207 |      - |   20648 B |      184.36 |
|                          |            |                |             |             |           |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    377.5 ns |   7.10 ns |   0.39 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    860.5 ns |  62.80 ns |   3.44 ns |  2.28 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,877.9 ns | 494.56 ns |  27.11 ns |  4.97 |    0.06 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    870.1 ns |  13.24 ns |   0.73 ns |  2.30 |    0.00 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  4,513.5 ns | 643.34 ns |  35.26 ns | 11.96 |    0.08 | 0.4578 | 0.0076 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,649.1 ns | 289.23 ns |  15.85 ns |  4.37 |    0.04 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,669.7 ns | 977.68 ns |  53.59 ns | 12.37 |    0.12 | 0.1373 |      - |    2400 B |       21.43 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 14,059.0 ns | 416.47 ns |  22.83 ns | 37.24 |    0.06 | 0.4578 |      - |    7696 B |       68.71 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,623.0 ns | 658.68 ns |  36.10 ns | 65.22 |    0.10 | 1.2207 |      - |   20648 B |      184.36 |
