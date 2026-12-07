```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     30.34 ns |    17.323 ns |   0.950 ns |     1.40 |    0.04 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     21.63 ns |     1.647 ns |   0.090 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 56,625.33 ns | 4,374.918 ns | 239.804 ns | 2,617.58 |   13.47 | 0.3052 | 0.2441 |    5287 B |       47.21 |
| GenericTypeConstruction |    107.01 ns |    18.885 ns |   1.035 ns |     4.95 |    0.05 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     66.73 ns |     7.352 ns |   0.403 ns |     3.08 |    0.02 | 0.0105 |      - |     176 B |        1.57 |
