```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     18.26 ns |     8.868 ns |   0.486 ns |     1.45 |    0.07 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     12.63 ns |    12.144 ns |   0.666 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 18,082.40 ns | 2,929.508 ns | 160.576 ns | 1,434.28 |   64.90 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     69.14 ns |    22.538 ns |   1.235 ns |     5.48 |    0.26 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     42.29 ns |    11.103 ns |   0.609 ns |     3.35 |    0.16 | 0.0086 |      - |     144 B |        1.80 |
