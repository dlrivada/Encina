```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.38 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     | 1,204.1 ns |  14.51 ns | 9.60 ns |  1.00 | 0.0572 |     968 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   790.6 ns |   6.51 ns | 4.31 ns |  0.66 | 0.0334 |     568 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   770.8 ns |  13.73 ns | 9.08 ns |  0.64 | 0.0334 |     568 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,271.8 ns |  11.99 ns | 7.93 ns |  1.06 | 0.0591 |    1008 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,316.4 ns |  11.87 ns | 7.06 ns |  1.09 | 0.0591 |    1008 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   360.0 ns |   5.39 ns | 3.56 ns |  0.30 | 0.0343 |     576 B |        0.60 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   601.2 ns |   4.06 ns | 2.42 ns |  0.50 | 0.0763 |    1280 B |        1.32 |
|                              |            |                |             |            |           |         |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           | 1,259.9 ns | 121.27 ns | 6.65 ns |  1.00 | 0.0572 |     968 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   764.3 ns | 126.80 ns | 6.95 ns |  0.61 | 0.0334 |     568 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   774.6 ns |  42.71 ns | 2.34 ns |  0.61 | 0.0334 |     568 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,316.3 ns |  77.83 ns | 4.27 ns |  1.04 | 0.0591 |    1008 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,275.3 ns |  15.89 ns | 0.87 ns |  1.01 | 0.0591 |    1008 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   357.4 ns |  49.87 ns | 2.73 ns |  0.28 | 0.0343 |     576 B |        0.60 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   593.3 ns | 145.92 ns | 8.00 ns |  0.47 | 0.0763 |    1280 B |        1.32 |
