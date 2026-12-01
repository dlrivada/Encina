```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     38.92 ns |      9.957 ns |   0.546 ns |     1.42 |    0.02 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     27.46 ns |      0.821 ns |   0.045 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 71,029.64 ns | 12,758.773 ns | 699.351 ns | 2,586.40 |   22.36 | 0.2441 | 0.1221 |    5275 B |       47.10 |
| GenericTypeConstruction |    128.80 ns |      9.659 ns |   0.529 ns |     4.69 |    0.02 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     80.98 ns |     17.609 ns |   0.965 ns |     2.95 |    0.03 | 0.0105 |      - |     176 B |        1.57 |
