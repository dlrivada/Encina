```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Median       | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|-------------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     38.17 ns |   0.523 ns |   0.782 ns |     38.07 ns |     1.33 |    0.03 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     28.60 ns |   0.190 ns |   0.278 ns |     28.56 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 94,466.05 ns | 331.187 ns | 485.449 ns | 94,487.28 ns | 3,303.29 |   35.65 | 0.2441 | 0.1221 |    5283 B |       47.17 |
| GenericTypeConstruction |    129.31 ns |   5.047 ns |   7.397 ns |    133.89 ns |     4.52 |    0.26 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     76.79 ns |   0.545 ns |   0.799 ns |     76.62 ns |     2.69 |    0.04 | 0.0105 |      - |     176 B |        1.57 |
