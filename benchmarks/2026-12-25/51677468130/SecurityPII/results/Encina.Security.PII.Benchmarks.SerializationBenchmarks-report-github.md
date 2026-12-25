```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |------------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| Serialize_Small          | Job-YFEFPZ | 10             | Default     | 3           |    340.6 ns |  1.06 ns |   0.63 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | Job-YFEFPZ | 10             | Default     | 3           |    668.7 ns |  1.74 ns |   1.15 ns |  1.96 |    0.00 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | Job-YFEFPZ | 10             | Default     | 3           |  1,439.9 ns | 20.01 ns |  11.91 ns |  4.23 |    0.03 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | Job-YFEFPZ | 10             | Default     | 3           |    642.7 ns |  1.96 ns |   1.17 ns |  1.89 |    0.00 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | Job-YFEFPZ | 10             | Default     | 3           |  3,485.0 ns | 97.43 ns |  64.44 ns | 10.23 |    0.18 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | Job-YFEFPZ | 10             | Default     | 3           |  1,040.2 ns |  4.26 ns |   2.82 ns |  3.05 |    0.01 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | Job-YFEFPZ | 10             | Default     | 3           |  3,324.3 ns | 11.86 ns |   7.84 ns |  9.76 |    0.03 | 0.0267 |    2400 B |       21.43 |
| MaskObject_Medium        | Job-YFEFPZ | 10             | Default     | 3           | 10,424.6 ns | 55.50 ns |  36.71 ns | 30.60 |    0.12 | 0.0916 |    7696 B |       68.71 |
| MaskObject_Large         | Job-YFEFPZ | 10             | Default     | 3           | 19,569.2 ns | 98.07 ns |  64.87 ns | 57.45 |    0.21 | 0.2441 |   20648 B |      184.36 |
|                          |            |                |             |             |             |          |           |       |         |        |           |             |
| Serialize_Small          | MediumRun  | 15             | 2           | 10          |    340.8 ns |  1.60 ns |   2.29 ns |  1.00 |    0.00 | 0.0010 |     112 B |        1.00 |
| Serialize_Medium         | MediumRun  | 15             | 2           | 10          |    668.1 ns |  1.00 ns |   1.44 ns |  1.96 |    0.01 | 0.0038 |     392 B |        3.50 |
| Serialize_Large          | MediumRun  | 15             | 2           | 10          |  1,540.3 ns | 20.19 ns |  30.22 ns |  4.52 |    0.09 | 0.0439 |    3784 B |       33.79 |
| SerializeRoundtrip_Small | MediumRun  | 15             | 2           | 10          |    641.9 ns |  0.90 ns |   1.29 ns |  1.88 |    0.01 | 0.0019 |     232 B |        2.07 |
| SerializeRoundtrip_Large | MediumRun  | 15             | 2           | 10          |  3,615.9 ns | 11.35 ns |  16.64 ns | 10.61 |    0.08 | 0.0916 |    7688 B |       68.64 |
| ParseAndModify_Small     | MediumRun  | 15             | 2           | 10          |  1,034.5 ns |  1.43 ns |   2.01 ns |  3.04 |    0.02 | 0.0095 |     840 B |        7.50 |
| MaskObject_Small         | MediumRun  | 15             | 2           | 10          |  3,312.7 ns |  5.78 ns |   8.48 ns |  9.72 |    0.07 | 0.0267 |    2400 B |       21.43 |
| MaskObject_Medium        | MediumRun  | 15             | 2           | 10          | 10,356.2 ns | 14.16 ns |  21.19 ns | 30.39 |    0.21 | 0.0916 |    7696 B |       68.71 |
| MaskObject_Large         | MediumRun  | 15             | 2           | 10          | 19,347.8 ns | 99.14 ns | 148.39 ns | 56.77 |    0.57 | 0.2441 |   20648 B |      184.36 |
