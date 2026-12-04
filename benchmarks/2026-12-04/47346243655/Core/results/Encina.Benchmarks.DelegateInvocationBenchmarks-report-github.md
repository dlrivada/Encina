```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.05 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     32.56 ns |     3.896 ns |   0.214 ns |     1.32 |    0.01 | 0.0013 |      - |     112 B |        1.00 |
| DirectCall              |     24.76 ns |     4.114 ns |   0.225 ns |     1.00 |    0.00 | 0.0013 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 25,721.61 ns | 2,297.332 ns | 125.925 ns | 1,038.78 |    9.31 | 0.0610 | 0.0305 |    5287 B |       47.21 |
| GenericTypeConstruction |     98.62 ns |     1.349 ns |   0.074 ns |     3.98 |    0.03 | 0.0020 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     69.21 ns |     5.877 ns |   0.322 ns |     2.80 |    0.02 | 0.0020 |      - |     176 B |        1.57 |
