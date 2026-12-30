```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    474.4 ns |     4.35 ns |   2.59 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    901.6 ns |     4.69 ns |   3.10 ns |  1.90 |    0.01 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,822.2 ns |    12.58 ns |   6.58 ns |  3.84 |    0.02 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    855.3 ns |     1.21 ns |   0.63 ns |  1.80 |    0.01 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  4,273.1 ns |    50.67 ns |  33.52 ns |  9.01 |    0.08 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,366.2 ns |    10.01 ns |   6.62 ns |  2.88 |    0.02 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  5,306.5 ns |    38.83 ns |  25.68 ns | 11.19 |    0.08 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 17,255.3 ns |    48.65 ns |  32.18 ns | 36.37 |    0.20 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 31,799.5 ns |   267.59 ns | 176.99 ns | 67.03 |    0.50 | 0.2441 |   20880 B |      186.43 |
|                          |            |                |             |             |             |           |       |         |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    471.7 ns |    32.76 ns |   1.80 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    887.7 ns |    92.33 ns |   5.06 ns |  1.88 |    0.01 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,797.9 ns |    71.95 ns |   3.94 ns |  3.81 |    0.01 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    856.4 ns |    29.16 ns |   1.60 ns |  1.82 |    0.01 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  4,231.3 ns |   369.19 ns |  20.24 ns |  8.97 |    0.05 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,388.1 ns |    85.31 ns |   4.68 ns |  2.94 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  5,275.5 ns |   514.92 ns |  28.22 ns | 11.18 |    0.06 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 17,162.0 ns |   337.17 ns |  18.48 ns | 36.39 |    0.12 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 31,578.1 ns | 1,476.19 ns |  80.91 ns | 66.95 |    0.27 | 0.2441 |   20880 B |      186.43 |
