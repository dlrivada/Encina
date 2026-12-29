```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    316.4 ns |     3.67 ns |   2.19 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    678.1 ns |     4.36 ns |   2.89 ns |  2.14 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,490.5 ns |    36.64 ns |  21.81 ns |  4.71 |    0.07 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    651.9 ns |     2.51 ns |   1.49 ns |  2.06 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,813.1 ns |   101.56 ns |  67.18 ns | 12.05 |    0.22 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,230.6 ns |     9.46 ns |   6.26 ns |  3.89 |    0.03 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,297.1 ns |    17.46 ns |  11.55 ns | 13.58 |    0.10 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,628.0 ns |   247.00 ns | 146.98 ns | 43.07 |    0.52 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 24,178.8 ns |   127.33 ns |  84.22 ns | 76.41 |    0.56 | 1.2207 | 0.0305 |   20880 B |      186.43 |
|                          |            |                |             |             |             |           |       |         |        |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    302.6 ns |     9.34 ns |   0.51 ns |  1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    673.5 ns |   114.83 ns |   6.29 ns |  2.23 |    0.02 | 0.0229 |      - |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,569.1 ns | 1,182.01 ns |  64.79 ns |  5.19 |    0.19 | 0.2251 |      - |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    664.7 ns |    55.70 ns |   3.05 ns |  2.20 |    0.01 | 0.0134 |      - |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,805.9 ns |   656.05 ns |  35.96 ns | 12.58 |    0.10 | 0.4578 | 0.0114 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,242.2 ns |    92.76 ns |   5.08 ns |  4.11 |    0.02 | 0.0496 |      - |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,327.1 ns |   274.59 ns |  15.05 ns | 14.30 |    0.05 | 0.1526 |      - |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 13,476.8 ns | 1,587.39 ns |  87.01 ns | 44.54 |    0.26 | 0.4730 |      - |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,393.6 ns | 1,534.21 ns |  84.10 ns | 80.62 |    0.27 | 1.2207 | 0.0305 |   20880 B |      186.43 |
