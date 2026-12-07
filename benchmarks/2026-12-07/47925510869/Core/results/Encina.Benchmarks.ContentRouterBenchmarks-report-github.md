```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                       | Job        | IterationCount | LaunchCount | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------------------- |----------- |--------------- |------------ |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| SimpleRoute_SingleCondition  | Job-YFEFPZ | 10             | Default     |   930.5 ns |  13.25 ns |  7.89 ns |  1.00 |    0.00 | 0.0582 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | Job-YFEFPZ | 10             | Default     |   647.1 ns |   2.79 ns |  1.66 ns |  0.70 |    0.01 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | Job-YFEFPZ | 10             | Default     |   646.5 ns |   6.83 ns |  4.52 ns |  0.69 |    0.01 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | Job-YFEFPZ | 10             | Default     | 1,009.9 ns |  16.07 ns |  9.56 ns |  1.09 |    0.01 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | Job-YFEFPZ | 10             | Default     | 1,045.0 ns |  17.39 ns | 11.50 ns |  1.12 |    0.01 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | Job-YFEFPZ | 10             | Default     |   306.2 ns |   6.12 ns |  4.05 ns |  0.33 |    0.00 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | Job-YFEFPZ | 10             | Default     |   521.5 ns |  25.09 ns | 16.59 ns |  0.56 |    0.02 | 0.0763 |    1280 B |        1.31 |
|                              |            |                |             |            |           |          |       |         |        |           |             |
| SimpleRoute_SingleCondition  | ShortRun   | 3              | 1           |   971.9 ns | 304.51 ns | 16.69 ns |  1.00 |    0.00 | 0.0572 |     976 B |        1.00 |
| ComplexRoute_FirstMatch      | ShortRun   | 3              | 1           |   751.3 ns | 197.94 ns | 10.85 ns |  0.77 |    0.02 | 0.0334 |     568 B |        0.58 |
| ComplexRoute_DefaultFallback | ShortRun   | 3              | 1           |   649.2 ns |  38.21 ns |  2.09 ns |  0.67 |    0.01 | 0.0334 |     568 B |        0.58 |
| ManyRoutes_FirstMatch        | ShortRun   | 3              | 1           | 1,028.2 ns | 346.23 ns | 18.98 ns |  1.06 |    0.02 | 0.0591 |    1016 B |        1.04 |
| ManyRoutes_LateMatch         | ShortRun   | 3              | 1           | 1,028.5 ns | 148.63 ns |  8.15 ns |  1.06 |    0.02 | 0.0591 |    1016 B |        1.04 |
| BuildDefinition_Simple       | ShortRun   | 3              | 1           |   292.4 ns |  68.76 ns |  3.77 ns |  0.30 |    0.01 | 0.0343 |     576 B |        0.59 |
| BuildDefinition_Complex      | ShortRun   | 3              | 1           |   512.0 ns | 120.25 ns |  6.59 ns |  0.53 |    0.01 | 0.0763 |    1280 B |        1.31 |
