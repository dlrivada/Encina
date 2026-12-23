```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,127.6 ns |    11.48 ns |  7.60 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   673.2 ns |     9.23 ns |  5.49 ns |  0.60 |    0.01 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   682.6 ns |     9.85 ns |  6.51 ns |  0.61 |    0.01 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,272.4 ns |     9.37 ns |  5.58 ns |  1.13 |    0.01 | 0.0553 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,218.3 ns |     8.99 ns |  5.94 ns |  1.08 |    0.01 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   346.8 ns |     5.64 ns |  3.73 ns |  0.31 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   603.2 ns |     8.24 ns |  5.45 ns |  0.53 |    0.01 | 0.0763 |    1280 B |        1.42 |
|                              |            |                |             |            |             |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,127.9 ns |   133.53 ns |  7.32 ns |  1.00 |    0.00 | 0.0534 |     904 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   653.1 ns |    58.08 ns |  3.18 ns |  0.58 |    0.00 | 0.0315 |     536 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   634.1 ns |    87.07 ns |  4.77 ns |  0.56 |    0.00 | 0.0315 |     536 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,209.5 ns |   144.13 ns |  7.90 ns |  1.07 |    0.01 | 0.0553 |     944 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,225.0 ns | 1,096.78 ns | 60.12 ns |  1.09 |    0.05 | 0.0553 |     944 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   362.1 ns |    89.20 ns |  4.89 ns |  0.32 |    0.00 | 0.0343 |     576 B |        0.64 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   593.3 ns |   181.50 ns |  9.95 ns |  0.53 |    0.01 | 0.0763 |    1280 B |        1.42 |
