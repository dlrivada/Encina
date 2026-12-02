```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     37.41 ns |     3.149 ns |   0.173 ns |     1.32 |    0.02 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     28.33 ns |     6.831 ns |   0.374 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 95,623.38 ns | 3,240.452 ns | 177.620 ns | 3,375.77 |   38.80 | 0.2441 | 0.1221 |    5275 B |       47.10 |
| GenericTypeConstruction |    155.56 ns |    12.244 ns |   0.671 ns |     5.49 |    0.07 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     80.55 ns |    27.508 ns |   1.508 ns |     2.84 |    0.06 | 0.0105 |      - |     176 B |        1.57 |
