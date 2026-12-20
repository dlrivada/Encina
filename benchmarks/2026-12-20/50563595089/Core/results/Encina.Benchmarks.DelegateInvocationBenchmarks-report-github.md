```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.76GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.41 ns |   0.368 ns |   0.552 ns |     1.35 |    0.04 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     21.04 ns |   0.402 ns |   0.589 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,573.64 ns | 356.164 ns | 522.060 ns | 4,546.78 |  125.33 | 0.2441 | 0.1221 |    5283 B |       66.04 |
| GenericTypeConstruction |    115.90 ns |   1.397 ns |   2.047 ns |     5.51 |    0.18 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     70.64 ns |   0.560 ns |   0.839 ns |     3.36 |    0.10 | 0.0086 |      - |     144 B |        1.80 |
