```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     29.22 ns |      1.834 ns |   0.101 ns |     1.32 |    0.01 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     22.06 ns |      3.007 ns |   0.165 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 53,659.08 ns | 10,833.105 ns | 593.799 ns | 2,432.61 |   28.16 | 0.3052 | 0.2441 |    5455 B |       48.71 |
| GenericTypeConstruction |    131.06 ns |     79.060 ns |   4.334 ns |     5.94 |    0.17 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     68.50 ns |      9.517 ns |   0.522 ns |     3.11 |    0.03 | 0.0105 |      - |     176 B |        1.57 |
