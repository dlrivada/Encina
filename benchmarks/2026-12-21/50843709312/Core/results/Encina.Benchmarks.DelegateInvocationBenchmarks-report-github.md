```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.88 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.08 ns |      4.310 ns |   0.236 ns |     1.96 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.30 ns |      2.046 ns |   0.112 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 56,682.01 ns | 12,420.021 ns | 680.783 ns | 3,963.34 |   49.30 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     95.23 ns |     23.275 ns |   1.276 ns |     6.66 |    0.09 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     58.31 ns |     27.637 ns |   1.515 ns |     4.08 |    0.10 | 0.0086 |      - |     144 B |        1.80 |
