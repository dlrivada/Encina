```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.51 ns |   0.277 ns |   0.415 ns |     1.35 |    0.04 | 0.0048 |      - |      80 B |        1.00 |
| DirectCall              |     21.07 ns |   0.420 ns |   0.629 ns |     1.00 |    0.00 | 0.0048 |      - |      80 B |        1.00 |
| ExpressionCompilation   | 95,780.74 ns | 362.477 ns | 531.314 ns | 4,549.61 |  136.91 | 0.2441 | 0.1221 |    5283 B |       66.04 |
| GenericTypeConstruction |    115.88 ns |   1.019 ns |   1.525 ns |     5.50 |    0.18 | 0.0086 |      - |     144 B |        1.80 |
| MethodInfoInvoke        |     71.45 ns |   0.854 ns |   1.252 ns |     3.39 |    0.12 | 0.0086 |      - |     144 B |        1.80 |
