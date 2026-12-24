```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev    | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     21.50 ns |     9.589 ns |  0.526 ns |     1.50 |    0.03 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.33 ns |     0.517 ns |  0.028 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 56,033.72 ns | 1,261.970 ns | 69.173 ns | 3,909.32 |    7.89 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     95.41 ns |     8.282 ns |  0.454 ns |     6.66 |    0.03 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     59.51 ns |    11.731 ns |  0.643 ns |     4.15 |    0.04 | 0.0086 |      - |     144 B |        1.80 |
