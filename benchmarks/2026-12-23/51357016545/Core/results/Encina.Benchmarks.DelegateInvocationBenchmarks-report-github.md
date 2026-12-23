```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     30.08 ns |      9.031 ns |   0.495 ns |     1.43 |    0.03 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     21.10 ns |      5.568 ns |   0.305 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,984.14 ns | 11,854.323 ns | 649.775 ns | 4,549.04 |   62.60 | 0.2441 | 0.1221 |    5275 B |       65.94 |
| GenericTypeConstruction |    116.05 ns |      2.316 ns |   0.127 ns |     5.50 |    0.07 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     71.97 ns |     29.491 ns |   1.617 ns |     3.41 |    0.08 | 0.0086 |      - |     144 B |        1.80 |
