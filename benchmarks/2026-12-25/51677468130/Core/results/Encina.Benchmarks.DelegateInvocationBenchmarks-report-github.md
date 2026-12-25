```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     26.85 ns |   0.231 ns |   0.316 ns |     1.49 |    0.02 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     18.07 ns |   0.024 ns |   0.035 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 71,193.79 ns | 541.960 ns | 811.180 ns | 3,938.98 |   44.77 | 0.2441 | 0.1221 |    5283 B |       66.04 |
| GenericTypeConstruction |    124.23 ns |   1.867 ns |   2.678 ns |     6.87 |    0.15 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     76.76 ns |   0.575 ns |   0.842 ns |     4.25 |    0.05 | 0.0086 |      - |     144 B |        1.80 |
