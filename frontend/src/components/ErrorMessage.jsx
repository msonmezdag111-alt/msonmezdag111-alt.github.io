export default function ErrorMessage({ error }) {
  if (!error) {
    return null;
  }
  const fieldErrors = Object.values(error.errors ?? {}).flat();
  return (
    <div role="alert" className="error">
      <p>{error.message}</p>
      {fieldErrors.length > 0 && (
        <ul>
          {fieldErrors.map(text => <li key={text}>{text}</li>)}
        </ul>
      )}
    </div>
  );
}
