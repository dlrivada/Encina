```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.39 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     30.89 ns |     5.480 ns |   0.300 ns |     1.88 |    0.04 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     16.46 ns |     7.481 ns |   0.410 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 17,378.67 ns | 7,710.443 ns | 422.635 ns | 1,056.52 |   31.87 | 0.3052 | 0.2747 |    5287 B |       47.21 |
| GenericTypeConstruction |     71.04 ns |     9.386 ns |   0.514 ns |     4.32 |    0.10 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     49.87 ns |    33.223 ns |   1.821 ns |     3.03 |    0.12 | 0.0105 |      - |     176 B |        1.57 |
