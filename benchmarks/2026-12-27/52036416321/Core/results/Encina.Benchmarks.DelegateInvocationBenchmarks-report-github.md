```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.59 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Median       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     23.02 ns |   1.152 ns |   1.653 ns |     22.11 ns |     1.57 |    0.11 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     14.68 ns |   0.122 ns |   0.178 ns |     14.67 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 57,057.15 ns | 395.724 ns | 580.047 ns | 56,993.94 ns | 3,886.83 |   60.56 | 0.3052 | 0.2441 |    5287 B |       66.09 |
| GenericTypeConstruction |     98.21 ns |   1.591 ns |   2.332 ns |     99.40 ns |     6.69 |    0.18 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     62.09 ns |   0.589 ns |   0.881 ns |     62.03 ns |     4.23 |    0.08 | 0.0086 |      - |     144 B |        1.80 |
