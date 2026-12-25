```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                       | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |------------ |-----------:|---------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| GenerateKey_WithTemplate     | Job-YFEFPZ | 10             | Default     | 3           | 1,468.9 ns |  9.02 ns |  5.37 ns | 1,468.6 ns |  0.71 |    0.00 | 0.0153 |    1360 B |        1.36 |
| GeneratePattern              | Job-YFEFPZ | 10             | Default     | 3           |   111.4 ns |  0.71 ns |  0.47 ns |   111.3 ns |  0.05 |    0.00 | 0.0030 |     256 B |        0.26 |
| GeneratePattern_WithTemplate | Job-YFEFPZ | 10             | Default     | 3           |   276.3 ns |  3.89 ns |  2.57 ns |   277.2 ns |  0.13 |    0.00 | 0.0105 |     896 B |        0.90 |
| GenerateKey_ComplexQuery     | Job-YFEFPZ | 10             | Default     | 3           | 2,658.4 ns | 12.79 ns |  8.46 ns | 2,655.7 ns |  1.28 |    0.01 | 0.0191 |    1648 B |        1.65 |
| GenerateKey_SimpleQuery      | Job-YFEFPZ | 10             | Default     | 3           | 2,082.2 ns |  9.99 ns |  6.61 ns | 2,080.5 ns |  1.00 |    0.00 | 0.0114 |    1000 B |        1.00 |
|                              |            |                |             |             |            |          |          |            |       |         |        |           |             |
| GenerateKey_WithTemplate     | MediumRun  | 15             | 2           | 10          | 1,505.4 ns | 21.79 ns | 31.25 ns | 1,509.7 ns |  0.71 |    0.01 | 0.0153 |    1360 B |        1.36 |
| GeneratePattern              | MediumRun  | 15             | 2           | 10          |   134.4 ns | 17.33 ns | 25.40 ns |   111.2 ns |  0.06 |    0.01 | 0.0030 |     256 B |        0.26 |
| GeneratePattern_WithTemplate | MediumRun  | 15             | 2           | 10          |   344.1 ns | 35.73 ns | 51.24 ns |   300.0 ns |  0.16 |    0.02 | 0.0105 |     896 B |        0.90 |
| GenerateKey_ComplexQuery     | MediumRun  | 15             | 2           | 10          | 2,674.4 ns | 25.52 ns | 38.20 ns | 2,671.7 ns |  1.26 |    0.02 | 0.0191 |    1648 B |        1.65 |
| GenerateKey_SimpleQuery      | MediumRun  | 15             | 2           | 10          | 2,114.6 ns |  5.13 ns |  7.19 ns | 2,113.4 ns |  1.00 |    0.00 | 0.0114 |    1000 B |        1.00 |
