```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.48 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     17.58 ns |      4.509 ns |   0.247 ns |     1.57 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     11.17 ns |      0.911 ns |   0.050 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 17,251.35 ns | 12,575.143 ns | 689.286 ns | 1,544.46 |   53.78 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     63.76 ns |     24.684 ns |   1.353 ns |     5.71 |    0.11 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     40.63 ns |      9.590 ns |   0.526 ns |     3.64 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
