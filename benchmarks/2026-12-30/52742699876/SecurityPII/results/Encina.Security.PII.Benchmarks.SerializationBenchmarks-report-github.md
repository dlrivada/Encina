```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    310.3 ns |     2.82 ns |   1.68 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    673.4 ns |     1.31 ns |   0.87 ns |  2.17 |    0.01 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,516.2 ns |    28.61 ns |  18.92 ns |  4.89 |    0.06 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    651.0 ns |     5.76 ns |   3.81 ns |  2.10 |    0.02 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,533.5 ns |    39.52 ns |  20.67 ns | 11.39 |    0.09 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,209.1 ns |     3.21 ns |   1.68 ns |  3.90 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,224.2 ns |    16.06 ns |   8.40 ns | 13.61 |    0.07 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,096.8 ns |    47.49 ns |  28.26 ns | 42.20 |    0.23 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 23,972.8 ns |   223.83 ns | 133.20 ns | 77.25 |    0.57 | 1.2207 | 0.0305 |   20880 B |      186.43 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    298.7 ns |     6.65 ns |   0.36 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    659.8 ns |   268.23 ns |  14.70 ns |  2.21 |    0.04 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,448.4 ns |    42.89 ns |   2.35 ns |  4.85 |    0.01 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    674.6 ns |    17.12 ns |   0.94 ns |  2.26 |    0.00 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,575.0 ns | 1,009.96 ns |  55.36 ns | 11.97 |    0.16 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,221.9 ns |   208.70 ns |  11.44 ns |  4.09 |    0.03 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,309.6 ns |   770.20 ns |  42.22 ns | 14.43 |    0.12 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 13,262.2 ns | 1,297.00 ns |  71.09 ns | 44.40 |    0.21 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,192.2 ns | 2,523.36 ns | 138.31 ns | 80.99 |    0.41 | 1.2207 | 0.0305 |   20880 B |      186.43 |
