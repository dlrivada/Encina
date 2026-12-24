```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.29 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | Mean        | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     |    342.8 ns |   0.34 ns |  0.18 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     |    665.9 ns |   2.81 ns |  1.86 ns |  1.94 |    0.01 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     |  1,450.5 ns |  62.54 ns | 41.37 ns |  4.23 |    0.12 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     |    639.5 ns |   1.57 ns |  0.94 ns |  1.87 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     |  3,501.1 ns |  97.62 ns | 64.57 ns | 10.21 |    0.18 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     |  1,025.8 ns |   3.85 ns |  2.29 ns |  2.99 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     |  3,356.2 ns |   3.02 ns |  1.80 ns |  9.79 |    0.01 | 0.0267 |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 10,372.7 ns |  19.77 ns | 13.08 ns | 30.26 |    0.04 | 0.0916 |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 19,408.2 ns |  78.44 ns | 46.68 ns | 56.61 |    0.13 | 0.2441 |   20648 B |      184.36 |
|                          |            |                |             |             |           |          |       |         |        |           |             |
| Serialize_Small          | ShortRun   | 3              | 1           |    340.0 ns |   5.75 ns |  0.32 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | ShortRun   | 3              | 1           |    664.8 ns |  16.58 ns |  0.91 ns |  1.96 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | ShortRun   | 3              | 1           |  1,537.2 ns | 156.08 ns |  8.56 ns |  4.52 |    0.02 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | ShortRun   | 3              | 1           |    640.6 ns |  72.33 ns |  3.96 ns |  1.88 |    0.01 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | ShortRun   | 3              | 1           |  3,583.1 ns | 402.08 ns | 22.04 ns | 10.54 |    0.06 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | ShortRun   | 3              | 1           |  1,030.4 ns |  97.96 ns |  5.37 ns |  3.03 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | ShortRun   | 3              | 1           |  3,344.8 ns |  70.01 ns |  3.84 ns |  9.84 |    0.01 | 0.0267 |    2400 B |       21.43 |
| MaskObject_Medium        | ShortRun   | 3              | 1           | 10,410.6 ns | 916.86 ns | 50.26 ns | 30.62 |    0.13 | 0.0916 |    7696 B |       68.71 |
| MaskObject_Large         | ShortRun   | 3              | 1           | 19,539.5 ns | 367.11 ns | 20.12 ns | 57.47 |    0.07 | 0.2441 |   20648 B |      184.36 |
