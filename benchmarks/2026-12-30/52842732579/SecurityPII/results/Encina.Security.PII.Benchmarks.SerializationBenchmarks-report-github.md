```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    339.2 ns |     0.52 ns |  0.34 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    669.3 ns |     1.73 ns |  1.03 ns |  1.97 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,540.5 ns |    11.53 ns |  7.63 ns |  4.54 |    0.02 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    640.5 ns |     1.08 ns |  0.64 ns |  1.89 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,647.0 ns |    16.25 ns | 10.75 ns | 10.75 |    0.03 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,048.3 ns |     7.55 ns |  4.49 ns |  3.09 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,116.4 ns |    31.99 ns | 21.16 ns | 12.13 |    0.06 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,269.7 ns |    27.26 ns | 18.03 ns | 39.12 |    0.06 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 24,954.1 ns |   118.54 ns | 78.40 ns | 73.56 |    0.23 | 0.2441 |   20880 B |      186.43 |
|                          |            |                |             |             |             |          |       |         |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    338.3 ns |     8.81 ns |  0.48 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    665.1 ns |    11.26 ns |  0.62 ns |  1.97 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,545.6 ns |    66.53 ns |  3.65 ns |  4.57 |    0.01 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    637.5 ns |     8.05 ns |  0.44 ns |  1.88 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,619.2 ns |   164.09 ns |  8.99 ns | 10.70 |    0.03 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,035.6 ns |    83.65 ns |  4.59 ns |  3.06 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,059.8 ns |   225.23 ns | 12.35 ns | 12.00 |    0.03 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 13,336.1 ns | 1,206.11 ns | 66.11 ns | 39.42 |    0.18 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,756.4 ns |   641.32 ns | 35.15 ns | 73.17 |    0.13 | 0.2441 |   20880 B |      186.43 |
