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
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   903.5 ns |   6.03 ns |  3.99 ns |  1.00 | 0.0572 |     968 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   623.0 ns |   2.72 ns |  1.62 ns |  0.69 | 0.0334 |     568 B |        0.59 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   620.8 ns |   4.65 ns |  3.07 ns |  0.69 | 0.0334 |     568 B |        0.59 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     |   975.7 ns |  15.78 ns | 10.44 ns |  1.08 | 0.0591 |    1008 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,006.8 ns |  17.50 ns | 10.41 ns |  1.11 | 0.0591 |    1008 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   271.4 ns |   2.68 ns |  1.77 ns |  0.30 | 0.0343 |     576 B |        0.60 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   484.4 ns |  11.07 ns |  7.32 ns |  0.54 | 0.0763 |    1280 B |        1.32 |
|                              |            |                |             |            |           |          |       |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   919.2 ns | 190.64 ns | 10.45 ns |  1.00 | 0.0572 |     968 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   637.6 ns |  31.54 ns |  1.73 ns |  0.69 | 0.0334 |     568 B |        0.59 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   623.4 ns |  76.31 ns |  4.18 ns |  0.68 | 0.0334 |     568 B |        0.59 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           |   958.0 ns |  51.68 ns |  2.83 ns |  1.04 | 0.0591 |    1008 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           |   953.2 ns | 124.30 ns |  6.81 ns |  1.04 | 0.0601 |    1008 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   271.0 ns |  25.88 ns |  1.42 ns |  0.29 | 0.0343 |     576 B |        0.60 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   468.1 ns |  20.91 ns |  1.15 ns |  0.51 | 0.0763 |    1280 B |        1.32 |
