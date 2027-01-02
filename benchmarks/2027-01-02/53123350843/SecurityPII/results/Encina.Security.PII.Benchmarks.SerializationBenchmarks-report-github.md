```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    337.1 ns |   0.68 ns |  0.40 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    649.4 ns |   3.21 ns |  2.12 ns |  1.93 |    0.01 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,372.8 ns |  58.50 ns | 38.70 ns |  4.07 |    0.11 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    641.0 ns |   1.67 ns |  1.00 ns |  1.90 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,404.4 ns |  47.12 ns | 31.16 ns | 10.10 |    0.09 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,014.8 ns |   5.05 ns |  3.34 ns |  3.01 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  4,084.1 ns |  29.83 ns | 19.73 ns | 12.12 |    0.06 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 13,126.7 ns |  71.44 ns | 47.25 ns | 38.94 |    0.14 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 24,690.4 ns | 134.59 ns | 89.02 ns | 73.25 |    0.27 | 0.2441 |   20880 B |      186.43 |
|                          |            |                |             |             |           |          |       |         |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    340.1 ns |   2.23 ns |  0.12 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    662.0 ns |  28.20 ns |  1.55 ns |  1.95 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,400.6 ns |   4.18 ns |  0.23 ns |  4.12 |    0.00 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    641.9 ns |  13.57 ns |  0.74 ns |  1.89 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,312.7 ns | 321.10 ns | 17.60 ns |  9.74 |    0.04 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,026.9 ns |  30.14 ns |  1.65 ns |  3.02 |    0.00 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  4,119.1 ns | 255.26 ns | 13.99 ns | 12.11 |    0.04 | 0.0305 |    2600 B |       23.21 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 13,217.5 ns | 184.76 ns | 10.13 ns | 38.86 |    0.03 | 0.0916 |    7968 B |       71.14 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 24,717.4 ns | 302.95 ns | 16.61 ns | 72.67 |    0.05 | 0.2441 |   20880 B |      186.43 |
