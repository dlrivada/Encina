```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     48.54 ns |    10.885 ns |   0.597 ns |     1.52 |    0.02 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     31.87 ns |     7.250 ns |   0.397 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 97,446.96 ns | 5,828.565 ns | 319.483 ns | 3,057.78 |   34.00 | 0.2441 | 0.1221 |    5275 B |       47.10 |
| GenericTypeConstruction |    129.55 ns |    33.681 ns |   1.846 ns |     4.07 |    0.07 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     82.76 ns |    19.877 ns |   1.090 ns |     2.60 |    0.04 | 0.0105 |      - |     176 B |        1.57 |
