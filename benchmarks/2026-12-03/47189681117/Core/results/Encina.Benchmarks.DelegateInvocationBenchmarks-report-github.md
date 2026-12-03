```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.75 ns |     6.801 ns |   0.373 ns |     1.33 |    0.02 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     21.69 ns |     2.012 ns |   0.110 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 54,726.39 ns | 2,429.743 ns | 133.182 ns | 2,523.74 |   12.30 | 0.3052 | 0.2441 |    5287 B |       47.21 |
| GenericTypeConstruction |    102.22 ns |    22.989 ns |   1.260 ns |     4.71 |    0.05 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     65.28 ns |     4.796 ns |   0.263 ns |     3.01 |    0.02 | 0.0105 |      - |     176 B |        1.57 |
