```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev    | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     18.51 ns |     1.830 ns |  0.100 ns |     1.54 |    0.05 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     12.00 ns |     7.416 ns |  0.406 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 17,574.61 ns | 1,815.200 ns | 99.497 ns | 1,465.09 |   42.95 | 0.3052 | 0.2747 |    5287 B |       66.09 |
| GenericTypeConstruction |     67.35 ns |     6.688 ns |  0.367 ns |     5.61 |    0.16 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     44.11 ns |     9.196 ns |  0.504 ns |     3.68 |    0.11 | 0.0086 |      - |     144 B |        1.80 |
