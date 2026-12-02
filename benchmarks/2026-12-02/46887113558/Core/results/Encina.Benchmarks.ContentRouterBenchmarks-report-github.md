```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   921.4 ns |  20.30 ns | 13.43 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   640.2 ns |   3.95 ns |  2.07 ns |  0.70 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   663.2 ns |   6.66 ns |  3.96 ns |  0.72 |    0.01 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     |   977.5 ns |   9.19 ns |  4.81 ns |  1.06 |    0.02 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,000.8 ns |  19.30 ns | 12.76 ns |  1.09 |    0.02 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   286.2 ns |   2.96 ns |  1.76 ns |  0.31 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   497.3 ns |   5.35 ns |  3.54 ns |  0.54 |    0.01 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |            |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   925.6 ns |  49.71 ns |  2.72 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   647.3 ns |  25.38 ns |  1.39 ns |  0.70 |    0.00 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   662.8 ns |  20.68 ns |  1.13 ns |  0.72 |    0.00 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           |   989.4 ns |  83.27 ns |  4.56 ns |  1.07 |    0.01 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,014.4 ns | 430.74 ns | 23.61 ns |  1.10 |    0.02 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   285.3 ns |  49.85 ns |  2.73 ns |  0.31 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   492.3 ns |  99.32 ns |  5.44 ns |  0.53 |    0.01 | 0.0763 |    1280 B |        1.31 |
