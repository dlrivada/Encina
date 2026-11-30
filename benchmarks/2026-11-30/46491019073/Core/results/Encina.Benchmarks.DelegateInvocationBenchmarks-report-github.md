```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.12 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|-------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     32.76 ns |     1.810 ns |   0.099 ns |   1.29 |    0.01 | 0.0013 |      - |     112 B |        1.00 |
| DirectCall              |     25.47 ns |     1.615 ns |   0.089 ns |   1.00 |    0.00 | 0.0013 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 24,847.78 ns | 1,966.196 ns | 107.774 ns | 975.56 |    4.69 | 0.0610 | 0.0305 |    5287 B |       47.21 |
| GenericTypeConstruction |    106.32 ns |     8.928 ns |   0.489 ns |   4.17 |    0.02 | 0.0020 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     72.99 ns |    41.674 ns |   2.284 ns |   2.87 |    0.08 | 0.0020 |      - |     176 B |        1.57 |
