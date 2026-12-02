```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     28.91 ns |    17.293 ns |   0.948 ns |     1.35 |    0.04 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     21.36 ns |     0.464 ns |   0.025 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 55,894.81 ns | 2,767.613 ns | 151.702 ns | 2,616.50 |    6.71 | 0.3052 | 0.2441 |    5287 B |       47.21 |
| GenericTypeConstruction |    102.13 ns |     3.941 ns |   0.216 ns |     4.78 |    0.01 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     64.60 ns |    14.305 ns |   0.784 ns |     3.02 |    0.03 | 0.0105 |      - |     176 B |        1.57 |
