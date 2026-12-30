```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.12 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     16.01 ns |      0.957 ns |   0.052 ns |     1.56 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     10.25 ns |      0.141 ns |   0.008 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 15,711.62 ns | 11,722.903 ns | 642.572 ns | 1,532.41 |   54.29 | 0.3052 | 0.2899 |    5287 B |       66.09 |
| GenericTypeConstruction |     59.30 ns |      4.092 ns |   0.224 ns |     5.78 |    0.02 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     37.84 ns |     12.117 ns |   0.664 ns |     3.69 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
