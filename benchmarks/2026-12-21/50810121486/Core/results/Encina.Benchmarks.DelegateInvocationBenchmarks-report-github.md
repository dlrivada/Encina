```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     20.77 ns |      2.103 ns |   0.115 ns |     1.45 |    0.01 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.32 ns |      1.914 ns |   0.105 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 56,550.38 ns | 10,856.810 ns | 595.098 ns | 3,949.41 |   43.80 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     97.33 ns |    102.389 ns |   5.612 ns |     6.80 |    0.34 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     60.48 ns |     15.322 ns |   0.840 ns |     4.22 |    0.06 | 0.0086 |      - |     144 B |        1.80 |
